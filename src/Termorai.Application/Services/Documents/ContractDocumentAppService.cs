using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Processing;
using Termorai.Entities.Documents;
using Termorai.Entities.Reviews;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Managers.Audit;
using Termorai.Managers.Documents;
using Termorai.Models.Documents;
using Termorai.Permissions.Documents;
using Termorai.Profiles.Documents;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Processing;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;
using Volo.Abp.Users;

namespace Termorai.Services.Documents;

[Authorize(DocumentPermissions.Default)]
public class ContractDocumentAppService : TermoraiAppService, IContractDocumentAppService
{
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly IDocumentProcessingRunRepository _documentProcessingRunRepository;
    private readonly IWorkspaceSettingsRepository _workspaceSettingsRepository;
    private readonly IReviewTaskRepository _reviewTaskRepository;
    private readonly ContractDocumentManager _contractDocumentManager;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;
    private readonly DocumentMapper _documentMapper;

    public ContractDocumentAppService(
        IContractDocumentRepository contractDocumentRepository,
        IDocumentVersionRepository documentVersionRepository,
        IDocumentProcessingRunRepository documentProcessingRunRepository,
        IWorkspaceSettingsRepository workspaceSettingsRepository,
        IReviewTaskRepository reviewTaskRepository,
        ContractDocumentManager contractDocumentManager,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager,
        DocumentMapper documentMapper
    )
    {
        _contractDocumentRepository = contractDocumentRepository;
        _documentVersionRepository = documentVersionRepository;
        _documentProcessingRunRepository = documentProcessingRunRepository;
        _workspaceSettingsRepository = workspaceSettingsRepository;
        _reviewTaskRepository = reviewTaskRepository;
        _contractDocumentManager = contractDocumentManager;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
        _documentMapper = documentMapper;
    }

    [Authorize(DocumentPermissions.Upload)]
    public async Task<ContractDocumentDetailDto> UploadAsync(ContractDocumentUploadDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var collection = await _collectionAccessResolver.GetCollectionAsync(userId, input.CollectionId, cancellationToken: cancellationToken);
        var maxSize = await GetMaxUploadSizeAsync(cancellationToken);

        await using var stream = input.File.GetStream();
        var (document, version, run) = await _contractDocumentManager.UploadAsync(
            collection, userId, input.Title, new DocumentFile(stream, input.File.FileName ?? string.Empty, input.File.ContentType), maxSize, cancellationToken);

        if (collection.RequiresReview)
        {
            await _reviewTaskRepository.InsertAsync(
                new ReviewTask(GuidGenerator.Create(), document.TenantId!.Value, document.Id, version.Id, collection.Id, document.Title, null, null),
                autoSave: true, cancellationToken);
        }

        await _auditManager.RecordAsync(userId, AuditAction.DocumentUploaded, collection.Id, document.Id, version.Id,
            $"{version.FileName} ({version.SizeInBytes} bytes, sha256 {version.Sha256[..12]})", cancellationToken);
        return _documentMapper.ToDetailDto(document, [version], run);
    }

    [Authorize(DocumentPermissions.Upload)]
    public async Task<ContractDocumentDetailDto> UploadVersionAsync(Guid id, DocumentVersionUploadDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var document = await _collectionAccessResolver.GetDocumentAsync(userId, id, cancellationToken);
        var collection = await _collectionAccessResolver.GetCollectionAsync(userId, document.CollectionId, cancellationToken: cancellationToken);
        var maxSize = await GetMaxUploadSizeAsync(cancellationToken);

        await using var stream = input.File.GetStream();
        var (version, run) = await _contractDocumentManager.AddVersionAsync(
            collection, document, userId, new DocumentFile(stream, input.File.FileName ?? string.Empty, input.File.ContentType), maxSize, cancellationToken);

        await _auditManager.RecordAsync(userId, AuditAction.DocumentVersionUploaded, document.CollectionId, document.Id, version.Id,
            $"v{version.VersionNumber} {version.FileName}", cancellationToken);
        var versions = await _documentVersionRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        return _documentMapper.ToDetailDto(document, versions, run);
    }

    public async Task<PagedResultDto<ContractDocumentDto>> GetListAsync(ContractDocumentListInput input, CancellationToken cancellationToken = default)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var filter = new DocumentListFilter(input.CollectionId, input.Status, input.Filter, input.IncludeArchived);
        var totalCount = await _contractDocumentRepository.GetCountInScopeAsync(scope, filter, cancellationToken);
        var documents = await _contractDocumentRepository.GetListInScopeAsync(scope, filter, input.SkipCount, input.MaxResultCount, cancellationToken);
        return new PagedResultDto<ContractDocumentDto>(totalCount, documents.Select(_documentMapper.ToDto).ToList());
    }

    public async Task<ContractDocumentDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), id, cancellationToken);
        var versions = await _documentVersionRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        var run = document.CurrentVersionId is { } versionId
            ? await _documentProcessingRunRepository.FindByVersionAsync(versionId, includeDetails: true, cancellationToken)
            : null;
        return _documentMapper.ToDetailDto(document, versions, run);
    }

    [Authorize(DocumentPermissions.Download)]
    public async Task<IRemoteStreamContent> GetFileAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default)
    {
        var (document, version) = await GetVersionAsync(id, versionId, cancellationToken);
        var file = await _contractDocumentManager.GetFileAsync(version, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DocumentDownloaded, document.CollectionId, document.Id, version.Id,
            cancellationToken: cancellationToken);
        return new RemoteStreamContent(file.Content, file.FileName, file.ContentType);
    }

    public async Task<DocumentPagesDto> GetPagesAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default)
    {
        var (_, version) = await GetVersionAsync(id, versionId, cancellationToken);
        var json = await _contractDocumentManager.GetPagesAsync(version, cancellationToken)
                   ?? throw new BusinessException(ExceptionCodes.Document.NotReady);
        var pages = JsonSerializer.Deserialize<List<ExtractedPage>>(json, JsonSerializerOptionsProvider.Web) ?? [];
        return new DocumentPagesDto(version.Id, version.VersionNumber, pages.Select(p => new DocumentPageDto(p.PageNumber, p.Text)).ToList());
    }

    [Authorize(DocumentPermissions.Archive)]
    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), id, cancellationToken);
        document.Archive(Clock.Now);
        await _contractDocumentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DocumentArchived, document.CollectionId, document.Id,
            cancellationToken: cancellationToken);
    }

    [Authorize(DocumentPermissions.Retry)]
    public async Task<ProcessingRunDto> RetryProcessingAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), id, cancellationToken);
        document.EnsureNotArchived();
        var run = await _documentProcessingRunRepository.FindByVersionAsync(
                      document.CurrentVersionId ?? throw new BusinessException(ExceptionCodes.Processing.NotFound), includeDetails: true, cancellationToken)
                  ?? throw new BusinessException(ExceptionCodes.Processing.NotFound);
        run.Retry(Clock.Now);
        await _documentProcessingRunRepository.UpdateAsync(run, cancellationToken: cancellationToken);
        document.SyncStatus(run.DocumentVersionId, run.ToDocumentStatus(), document.Language);
        await _contractDocumentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ProcessingRetried, document.CollectionId, document.Id, run.Id,
            run.Stage.ToString(), cancellationToken);
        return _documentMapper.ToDto(run);
    }

    private async Task<(ContractDocument Document, DocumentVersion Version)> GetVersionAsync(Guid id, Guid versionId, CancellationToken cancellationToken)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), id, cancellationToken);
        var version = await _documentVersionRepository.FindByDocumentAsync(document.Id, versionId, cancellationToken)
                      ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
        return (document, version);
    }

    private async Task<long> GetMaxUploadSizeAsync(CancellationToken cancellationToken)
    {
        var settings = await _workspaceSettingsRepository.FindCurrentAsync(cancellationToken);
        return settings?.MaxUploadSizeInBytes ?? WorkspaceSettings.Defaults.MaxUploadSizeInMegabytes * 1024L * 1024L;
    }
}
