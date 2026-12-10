using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Extraction;

/// <summary>
/// One contract field of a document version: the model's value with its evidence and, separately, the human
/// decision. The model value is a suggestion; <see cref="EffectiveValue"/> is what the rest of the system uses.
/// Re-extraction updates the suggestion only and flags reviewed fields whose suggestion changed.
/// </summary>
public class ExtractedField : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public string FieldKey { get; private set; } = default!;
    public FieldValueType ValueType { get; private set; }

    /// <summary>Normalized model value; <c>null</c> when the model found no supported value.</summary>
    public string? AiValue { get; private set; }

    /// <summary>The source sentence the model quoted as evidence.</summary>
    public string? AiEvidence { get; private set; }

    public int? PageNumber { get; private set; }
    public Guid? ChunkId { get; private set; }
    public ExtractionQuality? Quality { get; private set; }
    public string Model { get; private set; } = default!;
    public string PromptVersion { get; private set; } = default!;
    public string SchemaVersion { get; private set; } = default!;
    public DateTime ExtractedAt { get; private set; }

    public FieldReviewStatus ReviewStatus { get; private set; }
    public string? HumanValue { get; private set; }
    public string? ReviewNote { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    /// <summary>The model's value changed after a human reviewed the field; the review should be looked at again.</summary>
    public bool AiChangedSinceReview { get; private set; }

    protected ExtractedField()
    {
    }

    public ExtractedField(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        string fieldKey,
        FieldValueType valueType
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        FieldKey = Check.NotNullOrWhiteSpace(fieldKey, nameof(fieldKey), ExtractionConstants.FieldKeyMaxLength);
        ValueType = valueType;
        ReviewStatus = FieldReviewStatus.Unreviewed;
    }

    /// <summary>The value to use: the human value when corrected, the model value when confirmed or unreviewed, none when rejected.</summary>
    public string? EffectiveValue => ReviewStatus switch
    {
        FieldReviewStatus.Corrected => HumanValue,
        FieldReviewStatus.Rejected or FieldReviewStatus.NotFound => null,
        _ => AiValue
    };

    public bool IsHumanVerified => ReviewStatus is FieldReviewStatus.Confirmed or FieldReviewStatus.Corrected;

    /// <summary>Stores the model output. A reviewed field keeps its decision and is flagged when the suggestion changed.</summary>
    public void ApplyAiResult(
        string? value,
        string? evidence,
        int? pageNumber,
        Guid? chunkId,
        ExtractionQuality? quality,
        string model,
        string promptVersion,
        string schemaVersion,
        DateTime now
    )
    {
        var changed = !string.Equals(AiValue, value, StringComparison.Ordinal);
        AiValue = value;
        AiEvidence = Truncate(evidence.TrimToNull(), ExtractionConstants.RawTextMaxLength);
        PageNumber = pageNumber > 0 ? pageNumber : null;
        ChunkId = chunkId;
        Quality = value is null ? null : quality;
        Model = Check.NotNullOrWhiteSpace(model, nameof(model), ProcessingConstants.ModelNameMaxLength);
        PromptVersion = Check.NotNullOrWhiteSpace(promptVersion, nameof(promptVersion), ProcessingConstants.VersionLabelMaxLength);
        SchemaVersion = Check.NotNullOrWhiteSpace(schemaVersion, nameof(schemaVersion), ProcessingConstants.VersionLabelMaxLength);
        ExtractedAt = now;

        if (ReviewStatus is FieldReviewStatus.Unreviewed or FieldReviewStatus.NotFound)
        {
            ReviewStatus = value is null ? FieldReviewStatus.NotFound : FieldReviewStatus.Unreviewed;
            return;
        }

        AiChangedSinceReview |= changed;
    }

    public void Confirm(Guid userId, string? note, DateTime now)
    {
        if (AiValue is null)
        {
            throw new BusinessException(ExceptionCodes.ExtractedField.InvalidValue);
        }

        SetReview(FieldReviewStatus.Confirmed, null, note, userId, now);
    }

    /// <param name="value">Already normalized for <see cref="ValueType"/>.</param>
    public void Correct(Guid userId, string value, string? note, DateTime now)
    {
        SetReview(FieldReviewStatus.Corrected, Check.NotNullOrWhiteSpace(value, nameof(value), ExtractionConstants.ValueMaxLength), note, userId, now);
    }

    public void Reject(Guid userId, string? note, DateTime now)
    {
        SetReview(FieldReviewStatus.Rejected, null, note, userId, now);
    }

    private void SetReview(FieldReviewStatus status, string? humanValue, string? note, Guid userId, DateTime now)
    {
        ReviewStatus = status;
        HumanValue = humanValue;
        ReviewNote = Check.Length(note.TrimToNull(), nameof(note), ExtractionConstants.NoteMaxLength);
        ReviewedByUserId = userId;
        ReviewedAt = now;
        AiChangedSinceReview = false;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
