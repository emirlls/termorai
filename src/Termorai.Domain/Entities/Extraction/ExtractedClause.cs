using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Extraction;

/// <summary>A clause the model classified in a version, with the excerpt and where it is. Replaced on each extraction.</summary>
public class ExtractedClause : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public ClauseType ClauseType { get; private set; }
    public string? Heading { get; private set; }
    public string Excerpt { get; private set; } = default!;
    public int? PageNumber { get; private set; }
    public Guid? ChunkId { get; private set; }
    public ExtractionQuality Quality { get; private set; }

    protected ExtractedClause()
    {
    }

    public ExtractedClause(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        ClauseType clauseType,
        string? heading,
        string excerpt,
        int? pageNumber,
        Guid? chunkId,
        ExtractionQuality quality
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        ClauseType = Enum.IsDefined(clauseType) ? clauseType : ClauseType.Other;
        Heading = Truncate(heading.TrimToNull(), ExtractionConstants.ClauseHeadingMaxLength);
        Excerpt = Truncate(Check.NotNullOrWhiteSpace(excerpt, nameof(excerpt)).Trim(), ExtractionConstants.ClauseTextMaxLength)!;
        PageNumber = pageNumber > 0 ? pageNumber : null;
        ChunkId = chunkId;
        Quality = quality;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
