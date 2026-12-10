using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Comparison;
using Termorai.Constants;
using Termorai.Dtos.Comparisons;
using Termorai.Entities.Documents;
using Termorai.Entities.Reviews;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Models.Comparison;
using Termorai.Permissions.Documents;
using Termorai.Permissions.Reviews;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Processing;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Risks;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Comparisons;

/// <summary>
/// Compares two indexed versions of one document: aligned sections, extracted field values and rule findings.
/// The comparison is computed on request from stored chunks; only the reviewer's "seen" marks are stored.
/// </summary>
[Authorize(DocumentPermissions.Default)]
public class VersionComparisonAppService : TermoraiAppService, IVersionComparisonAppService
{
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IRiskFindingRepository _riskFindingRepository;
    private readonly IVersionChangeReviewRepository _versionChangeReviewRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;

    public VersionComparisonAppService(
        IDocumentVersionRepository documentVersionRepository,
        IDocumentChunkRepository documentChunkRepository,
        IExtractedFieldRepository extractedFieldRepository,
        IRiskFindingRepository riskFindingRepository,
        IVersionChangeReviewRepository versionChangeReviewRepository,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager
    )
    {
        _documentVersionRepository = documentVersionRepository;
        _documentChunkRepository = documentChunkRepository;
        _extractedFieldRepository = extractedFieldRepository;
        _riskFindingRepository = riskFindingRepository;
        _versionChangeReviewRepository = versionChangeReviewRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
    }

    public async Task<VersionComparisonDto> CompareAsync(Guid documentId, VersionComparisonInput input, CancellationToken cancellationToken = default)
    {
        var (document, baseVersion, targetVersion) = await GetVersionsAsync(documentId, input.BaseVersionId, input.TargetVersionId, cancellationToken);

        var baseSections = await GetSectionsAsync(baseVersion, cancellationToken);
        var targetSections = await GetSectionsAsync(targetVersion, cancellationToken);
        var reviews = (await _versionChangeReviewRepository.GetListAsync(baseVersion.Id, targetVersion.Id, cancellationToken))
            .ToDictionary(r => r.ChangeKey);

        var changes = VersionComparer.Compare(baseSections, targetSections)
            .Where(c => input.IncludeUnchanged || c.ChangeType != ChangeType.Unchanged)
            .Select(c => ToDto(c, reviews.GetValueOrDefault(c.ChangeKey)))
            .ToList();

        return new VersionComparisonDto(
            document.Id, baseVersion.Id, targetVersion.Id, baseVersion.VersionNumber, targetVersion.VersionNumber,
            changes,
            await CompareFieldsAsync(baseVersion.Id, targetVersion.Id, cancellationToken),
            await CompareFindingsAsync(baseVersion.Id, targetVersion.Id, cancellationToken));
    }

    [Authorize(ReviewPermissions.Default)]
    public async Task MarkReviewedAsync(Guid documentId, ChangeReviewCreateDto input, CancellationToken cancellationToken = default)
    {
        var (document, baseVersion, targetVersion) = await GetVersionsAsync(documentId, input.BaseVersionId, input.TargetVersionId, cancellationToken);
        var existing = await _versionChangeReviewRepository.GetListAsync(baseVersion.Id, targetVersion.Id, cancellationToken);
        if (existing.Any(r => r.ChangeKey == input.ChangeKey))
        {
            return;
        }

        var userId = CurrentUser.GetId();
        await _versionChangeReviewRepository.InsertAsync(
            new VersionChangeReview(GuidGenerator.Create(), document.TenantId!.Value, document.Id, baseVersion.Id, targetVersion.Id,
                input.ChangeKey, input.ChangeType, userId, input.Note, Clock.Now),
            autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.VersionChangeReviewed, document.CollectionId, document.Id, targetVersion.Id,
            $"v{baseVersion.VersionNumber}->v{targetVersion.VersionNumber} {input.ChangeType}", cancellationToken);
    }

    private async Task<(ContractDocument Document, DocumentVersion Base, DocumentVersion Target)> GetVersionsAsync(
        Guid documentId,
        Guid baseVersionId,
        Guid targetVersionId,
        CancellationToken cancellationToken
    )
    {
        if (baseVersionId == targetVersionId)
        {
            throw new BusinessException(ExceptionCodes.Comparison.SameVersion);
        }

        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), documentId, cancellationToken);
        var baseVersion = await _documentVersionRepository.FindByDocumentAsync(document.Id, baseVersionId, cancellationToken)
                          ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
        var targetVersion = await _documentVersionRepository.FindByDocumentAsync(document.Id, targetVersionId, cancellationToken)
                            ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
        return (document, baseVersion, targetVersion);
    }

    private async Task<List<ComparableSection>> GetSectionsAsync(DocumentVersion version, CancellationToken cancellationToken)
    {
        var chunks = await _documentChunkRepository.GetListByVersionAsync(version.Id, cancellationToken);
        if (chunks.Count == 0)
        {
            throw new BusinessException(ExceptionCodes.Comparison.VersionNotIndexed).WithData(ExceptionDataKeys.Parameter, version.VersionNumber);
        }

        return chunks.OrderBy(c => c.ChunkIndex).Select(c => new ComparableSection(c.SectionHeading, c.Text, c.PageNumber)).ToList();
    }

    private async Task<List<FieldChangeDto>> CompareFieldsAsync(Guid baseVersionId, Guid targetVersionId, CancellationToken cancellationToken)
    {
        var baseFields = (await _extractedFieldRepository.GetListByVersionAsync(baseVersionId, cancellationToken))
            .ToDictionary(f => f.FieldKey, f => f.EffectiveValue);
        var targetFields = (await _extractedFieldRepository.GetListByVersionAsync(targetVersionId, cancellationToken))
            .ToDictionary(f => f.FieldKey, f => f.EffectiveValue);

        return baseFields.Keys.Union(targetFields.Keys)
            .Select(key => (key, before: baseFields.GetValueOrDefault(key), after: targetFields.GetValueOrDefault(key)))
            .Where(f => !string.Equals(f.before, f.after, StringComparison.Ordinal))
            .Select(f => new FieldChangeDto(f.key, f.before, f.after, ChangeOf(f.before, f.after)))
            .OrderBy(f => f.FieldKey, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<List<FindingChangeDto>> CompareFindingsAsync(Guid baseVersionId, Guid targetVersionId, CancellationToken cancellationToken)
    {
        var before = (await _riskFindingRepository.GetListByVersionAsync(baseVersionId, cancellationToken))
            .GroupBy(f => (f.RuleType, f.MessageCode)).ToDictionary(g => g.Key, g => g.First());
        var after = (await _riskFindingRepository.GetListByVersionAsync(targetVersionId, cancellationToken))
            .GroupBy(f => (f.RuleType, f.MessageCode)).ToDictionary(g => g.Key, g => g.First());

        var removed = before.Where(b => !after.ContainsKey(b.Key))
            .Select(b => new FindingChangeDto(b.Value.RuleType, b.Value.Severity, b.Value.MessageCode, ChangeType.Removed));
        var added = after.Where(a => !before.ContainsKey(a.Key))
            .Select(a => new FindingChangeDto(a.Value.RuleType, a.Value.Severity, a.Value.MessageCode, ChangeType.Added));
        var modified = after.Where(a => before.TryGetValue(a.Key, out var b) && b.Severity != a.Value.Severity)
            .Select(a => new FindingChangeDto(a.Value.RuleType, a.Value.Severity, a.Value.MessageCode, ChangeType.Modified));
        return removed.Concat(added).Concat(modified).ToList();
    }

    private static ChangeType ChangeOf(string? before, string? after) =>
        before is null ? ChangeType.Added : after is null ? ChangeType.Removed : ChangeType.Modified;

    private static SectionChangeDto ToDto(SectionChange change, VersionChangeReview? review)
    {
        return new SectionChangeDto(
            change.ChangeKey, change.ChangeType, change.Heading, change.BaseText, change.TargetText, change.BasePage, change.TargetPage,
            change.Similarity, review is not null, review?.ReviewedByUserId, review?.ReviewedAt);
    }
}
