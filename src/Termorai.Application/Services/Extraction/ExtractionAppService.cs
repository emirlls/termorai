using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Extraction;
using Termorai.Entities.Documents;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Managers.Audit;
using Termorai.Permissions.Extraction;
using Termorai.Processors;
using Termorai.Profiles.Extraction;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Extraction;

[Authorize(ExtractionPermissions.Default)]
public class ExtractionAppService : TermoraiAppService, IExtractionAppService
{
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IExtractedClauseRepository _extractedClauseRepository;
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly RiskReevaluator _riskReevaluator;
    private readonly ObligationSynchronizer _obligationSynchronizer;
    private readonly AuditManager _auditManager;
    private readonly ExtractionMapper _extractionMapper;

    public ExtractionAppService(
        IExtractedFieldRepository extractedFieldRepository,
        IExtractedClauseRepository extractedClauseRepository,
        IDocumentVersionRepository documentVersionRepository,
        CollectionAccessResolver collectionAccessResolver,
        RiskReevaluator riskReevaluator,
        ObligationSynchronizer obligationSynchronizer,
        AuditManager auditManager,
        ExtractionMapper extractionMapper
    )
    {
        _extractedFieldRepository = extractedFieldRepository;
        _extractedClauseRepository = extractedClauseRepository;
        _documentVersionRepository = documentVersionRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _riskReevaluator = riskReevaluator;
        _obligationSynchronizer = obligationSynchronizer;
        _auditManager = auditManager;
        _extractionMapper = extractionMapper;
    }

    public async Task<DocumentExtractionDto> GetAsync(Guid documentId, Guid? versionId, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), documentId, cancellationToken);
        var version = await GetVersionAsync(document, versionId, cancellationToken);
        var catalogOrder = ContractFieldCatalog.Fields.Select((f, i) => (f.Key, i)).ToDictionary(x => x.Key, x => x.i);
        var fields = (await _extractedFieldRepository.GetListByVersionAsync(version.Id, cancellationToken))
            .OrderBy(f => catalogOrder.GetValueOrDefault(f.FieldKey, int.MaxValue));
        var clauses = await _extractedClauseRepository.GetListByVersionAsync(version.Id, cancellationToken);
        return new DocumentExtractionDto(
            document.Id, version.Id, version.VersionNumber, ContractFieldCatalog.SchemaVersion,
            fields.Select(_extractionMapper.ToDto).ToList(), clauses.Select(_extractionMapper.ToDto).ToList());
    }

    [Authorize(ExtractionPermissions.Review)]
    public async Task<ExtractedFieldDto> ReviewFieldAsync(Guid fieldId, FieldReviewDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var field = await _extractedFieldRepository.FindAsync(fieldId, cancellationToken: cancellationToken)
                    ?? throw new BusinessException(ExceptionCodes.ExtractedField.NotFound);
        // The field is reachable only through a document the user may read.
        var document = await _collectionAccessResolver.GetDocumentAsync(userId, field.DocumentId, cancellationToken);
        document.EnsureNotArchived();

        var now = Clock.Now;
        AuditAction action;
        switch (input.Action)
        {
            case FieldReviewAction.Confirm:
                field.Confirm(userId, input.Note, now);
                action = AuditAction.FieldConfirmed;
                break;
            case FieldReviewAction.Correct:
                if (!FieldValueNormalizer.TryNormalize(field.ValueType, input.Value, out var normalized))
                {
                    throw new BusinessException(ExceptionCodes.ExtractedField.InvalidValue);
                }

                field.Correct(userId, normalized!, input.Note, now);
                action = AuditAction.FieldCorrected;
                break;
            default:
                field.Reject(userId, input.Note, now);
                action = AuditAction.FieldRejected;
                break;
        }

        await _extractedFieldRepository.UpdateAsync(field, autoSave: true, cancellationToken);
        var version = await _documentVersionRepository.GetAsync(field.DocumentVersionId, cancellationToken: cancellationToken);
        await _riskReevaluator.ReevaluateAsync(version, cancellationToken);
        await _obligationSynchronizer.SyncAsync(version, cancellationToken);
        await _auditManager.RecordAsync(userId, action, document.CollectionId, document.Id, field.Id, field.FieldKey, cancellationToken);
        return _extractionMapper.ToDto(field);
    }

    private async Task<DocumentVersion> GetVersionAsync(ContractDocument document, Guid? versionId, CancellationToken cancellationToken)
    {
        var id = versionId ?? document.CurrentVersionId ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
        return await _documentVersionRepository.FindByDocumentAsync(document.Id, id, cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
    }
}
