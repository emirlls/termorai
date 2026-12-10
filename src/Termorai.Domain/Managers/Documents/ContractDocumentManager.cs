using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Blobs;
using Termorai.Constants;
using Termorai.Entities.Collections;
using Termorai.Entities.Documents;
using Termorai.Entities.Processing;
using Termorai.Models.Documents;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Processing;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;

namespace Termorai.Managers.Documents;

/// <summary>
/// Keeps contract metadata and the blobs (original files, page text) consistent. Blobs are written before the rows
/// and removed only after the unit of work commits, so a failed transaction never leaves a row without its file.
/// Every new version is queued for processing in the same transaction.
/// </summary>
public class ContractDocumentManager : DomainService
{
    private readonly IBlobContainer<ContractDocumentContainer> _blobContainer;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly IDocumentProcessingRunRepository _documentProcessingRunRepository;
    private readonly DocumentUploadProcessor _documentUploadProcessor;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ContractDocumentManager(
        IBlobContainer<ContractDocumentContainer> blobContainer,
        IContractDocumentRepository contractDocumentRepository,
        IDocumentVersionRepository documentVersionRepository,
        IDocumentProcessingRunRepository documentProcessingRunRepository,
        DocumentUploadProcessor documentUploadProcessor,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        _blobContainer = blobContainer;
        _contractDocumentRepository = contractDocumentRepository;
        _documentVersionRepository = documentVersionRepository;
        _documentProcessingRunRepository = documentProcessingRunRepository;
        _documentUploadProcessor = documentUploadProcessor;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task<(ContractDocument Document, DocumentVersion Version, DocumentProcessingRun Run)> UploadAsync(
        Collection collection,
        Guid userId,
        string? title,
        DocumentFile file,
        long maxSizeInBytes,
        CancellationToken cancellationToken = default
    )
    {
        collection.EnsureNotArchived();
        var processed = await _documentUploadProcessor.ProcessAsync(file.FileName, file.Content, maxSizeInBytes, cancellationToken);
        var tenantId = collection.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);

        var documentTitle = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(processed.FileName) : title;
        var document = new ContractDocument(GuidGenerator.Create(), tenantId, collection.Id, documentTitle, userId);
        await _contractDocumentRepository.InsertAsync(document, cancellationToken: cancellationToken);

        var (version, run) = await AddVersionCoreAsync(collection, document, userId, processed, cancellationToken);
        return (document, version, run);
    }

    /// <param name="collection">The document's collection: it decides how far the new version is processed.</param>
    public async Task<(DocumentVersion Version, DocumentProcessingRun Run)> AddVersionAsync(
        Collection collection,
        ContractDocument document,
        Guid userId,
        DocumentFile file,
        long maxSizeInBytes,
        CancellationToken cancellationToken = default
    )
    {
        if (collection.Id != document.CollectionId)
        {
            throw new ArgumentException("The collection is not the document's collection.", nameof(collection));
        }

        collection.EnsureNotArchived();
        document.EnsureNotArchived();
        var processed = await _documentUploadProcessor.ProcessAsync(file.FileName, file.Content, maxSizeInBytes, cancellationToken);
        if (await _documentVersionRepository.ShaExistsAsync(document.Id, processed.Sha256, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Document.DuplicateVersion);
        }

        return await AddVersionCoreAsync(collection, document, userId, processed, cancellationToken);
    }

    public async Task<DocumentFile> GetFileAsync(DocumentVersion version, CancellationToken cancellationToken = default)
    {
        var content = await _blobContainer.GetAsync(version.BlobName, cancellationToken);
        return new DocumentFile(content, version.FileName, version.ContentType);
    }

    public async Task<byte[]> GetBytesAsync(DocumentVersion version, CancellationToken cancellationToken = default)
    {
        return await _blobContainer.GetAllBytesAsync(version.BlobName, cancellationToken);
    }

    public async Task<string> SavePagesAsync(DocumentVersion version, string pagesJson, CancellationToken cancellationToken = default)
    {
        var blobName = $"{ContractDocumentConstants.PagesBlobPrefix}{version.Id:N}";
        await _blobContainer.SaveAsync(blobName, Encoding.UTF8.GetBytes(pagesJson), overrideExisting: true, cancellationToken);
        return blobName;
    }

    public async Task<string?> GetPagesAsync(DocumentVersion version, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(version.PagesBlobName))
        {
            return null;
        }

        var bytes = await _blobContainer.GetAllBytesOrNullAsync(version.PagesBlobName, cancellationToken);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// Deletes the document rows the caller passes together with their blobs once the transaction commits; derived
    /// rows (chunks, fields, findings ...) are deleted by the caller in the same unit of work.
    /// </summary>
    public async Task DeleteAsync(ContractDocument document, CancellationToken cancellationToken = default)
    {
        var versions = await _documentVersionRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        var blobNames = new List<string>();
        foreach (var version in versions)
        {
            blobNames.Add(version.BlobName);
            if (!string.IsNullOrWhiteSpace(version.PagesBlobName))
            {
                blobNames.Add(version.PagesBlobName);
            }
        }

        await _documentVersionRepository.DeleteManyAsync(versions, autoSave: true, cancellationToken);
        await _contractDocumentRepository.HardDeleteAsync(document, autoSave: true, cancellationToken);
        DeleteBlobsAfterCommit(blobNames);
    }

    private async Task<(DocumentVersion Version, DocumentProcessingRun Run)> AddVersionCoreAsync(
        Collection collection,
        ContractDocument document,
        Guid userId,
        ProcessedDocument processed,
        CancellationToken cancellationToken
    )
    {
        var now = Clock.Now;
        var blobName = GuidGenerator.Create().ToString("N");
        var version = new DocumentVersion(
            GuidGenerator.Create(),
            document.TenantId!.Value,
            document.Id,
            document.CollectionId,
            document.StartNextVersion(),
            processed.FileName,
            processed.Info.ContentType,
            processed.Content.LongLength,
            processed.Sha256,
            blobName,
            userId,
            now
        );
        document.SetCurrentVersion(version.Id);
        var run = new DocumentProcessingRun(
            GuidGenerator.Create(), document.TenantId.Value, document.Id, version.Id, GuidGenerator.Create(), now,
            indexOnly: !collection.AnalyzesContracts);

        await _blobContainer.SaveAsync(blobName, processed.Content, overrideExisting: false, cancellationToken);
        try
        {
            await _documentVersionRepository.InsertAsync(version, cancellationToken: cancellationToken);
            await _documentProcessingRunRepository.InsertAsync(run, cancellationToken: cancellationToken);
            await _contractDocumentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        }
        catch
        {
            await _blobContainer.DeleteAsync(blobName, cancellationToken);
            throw;
        }

        return (version, run);
    }

    private void DeleteBlobsAfterCommit(IReadOnlyCollection<string> blobNames)
    {
        async Task DeleteBlobsAsync()
        {
            foreach (var blobName in blobNames)
            {
                await _blobContainer.DeleteAsync(blobName);
            }
        }

        if (_unitOfWorkManager.Current is { } unitOfWork)
        {
            unitOfWork.OnCompleted(DeleteBlobsAsync);
            return;
        }

        DeleteBlobsAsync().GetAwaiter().GetResult();
    }
}
