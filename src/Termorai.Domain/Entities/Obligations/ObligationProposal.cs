using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Obligations;

/// <summary>
/// An obligation the AI read from a clause of one contract version, with the contract's own sentence, where it is
/// and the date rule written there. It is only a suggestion: a person edits, flags, rejects or approves it, and
/// only approval creates an <see cref="Obligation"/>. A date counted from an event (delivery, acceptance) stays a
/// rule until a person gives the event's date.
/// </summary>
public class ObligationProposal : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }

    public ObligationCategory Category { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }

    /// <summary>The party that must act, as the contract names it ("Sağlayıcı").</summary>
    public string? ObligatedParty { get; private set; }

    public ResponsibleParty ResponsibleParty { get; private set; }
    public ObligationPriority Priority { get; private set; }

    /// <summary>The contract's sentence that states the duty.</summary>
    public string Evidence { get; private set; } = default!;

    public string? Heading { get; private set; }
    public string? ClauseNumber { get; private set; }
    public int? PageNumber { get; private set; }
    public Guid? ChunkId { get; private set; }
    public ExtractionQuality Quality { get; private set; }

    public ObligationRecurrence Recurrence { get; private set; }

    /// <summary>A contract date the deadline is counted from, or <see cref="ObligationAnchor.FixedDate"/>.</summary>
    public ObligationAnchor? Anchor { get; private set; }

    /// <summary>Signed: negative is before the anchor or the event.</summary>
    public int? OffsetValue { get; private set; }

    public ObligationOffsetUnit? OffsetUnit { get; private set; }
    public DateOnly? FixedDate { get; private set; }

    /// <summary>The event a deadline is counted from when it is not a contract date ("teslimattan").</summary>
    public string? ReferenceEvent { get; private set; }

    /// <summary>The words that state the deadline ("ayın ilk beş iş günü").</summary>
    public string? RuleText { get; private set; }

    public ProposalAmbiguity Ambiguities { get; private set; }
    public ObligationProposalStatus Status { get; private set; }
    public string Model { get; private set; } = default!;
    public string PromptVersion { get; private set; } = default!;

    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewNote { get; private set; }

    /// <summary>The decision was taken on the same clause of an earlier version and carried over.</summary>
    public bool IsCarriedOver { get; private set; }

    public Guid? ObligationId { get; private set; }

    protected ObligationProposal()
    {
    }

    public ObligationProposal(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        ObligationCategory category,
        string title,
        string? obligatedParty,
        string evidence,
        string? heading,
        string? clauseNumber,
        int? pageNumber,
        Guid? chunkId,
        ExtractionQuality quality,
        ObligationRecurrence recurrence,
        ObligationAnchor? anchor,
        int? offsetValue,
        ObligationOffsetUnit? offsetUnit,
        DateOnly? fixedDate,
        string? referenceEvent,
        string? ruleText,
        ProposalAmbiguity ambiguities,
        string model,
        string promptVersion
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        Category = Enum.IsDefined(category) ? category : ObligationCategory.Other;
        Title = Cut(Check.NotNullOrWhiteSpace(title, nameof(title)).Trim(), ObligationProposalConstants.TitleMaxLength)!;
        ObligatedParty = Cut(obligatedParty.TrimToNull(), ObligationProposalConstants.PartyMaxLength);
        Evidence = Cut(Check.NotNullOrWhiteSpace(evidence, nameof(evidence)).Trim(), ObligationProposalConstants.EvidenceMaxLength)!;
        Heading = Cut(heading.TrimToNull(), ObligationProposalConstants.HeadingMaxLength);
        ClauseNumber = Cut(clauseNumber.TrimToNull(), ObligationProposalConstants.ClauseNumberMaxLength);
        PageNumber = pageNumber > 0 ? pageNumber : null;
        ChunkId = chunkId;
        Quality = quality;
        Recurrence = Enum.IsDefined(recurrence) ? recurrence : ObligationRecurrence.None;
        var hasOffset = offsetValue is { } value && Math.Abs(value) <= ObligationConstants.MaxOffset && offsetUnit is { } unit && Enum.IsDefined(unit);
        Anchor = anchor is { } a && Enum.IsDefined(a) ? a : null;
        OffsetValue = hasOffset ? offsetValue : null;
        OffsetUnit = hasOffset ? offsetUnit : null;
        FixedDate = fixedDate;
        ReferenceEvent = Cut(referenceEvent.TrimToNull(), ObligationProposalConstants.ReferenceEventMaxLength);
        RuleText = Cut(ruleText.TrimToNull(), ObligationProposalConstants.RuleTextMaxLength);
        Ambiguities = ambiguities;
        Priority = DefaultPriority(Category);
        ResponsibleParty = ResponsibleParty.Unknown;
        Model = Cut(Check.NotNullOrWhiteSpace(model, nameof(model)), ObligationProposalConstants.ModelMaxLength)!;
        PromptVersion = Cut(Check.NotNullOrWhiteSpace(promptVersion, nameof(promptVersion)), ObligationProposalConstants.PromptVersionMaxLength)!;
        Status = ObligationProposalStatus.Pending;
    }

    public bool IsOpen => Status is ObligationProposalStatus.Pending or ObligationProposalStatus.NeedsReview;

    /// <summary>Deadlines that cost money or the contract when missed come first.</summary>
    public static ObligationPriority DefaultPriority(ObligationCategory category) => category switch
    {
        ObligationCategory.Termination or ObligationCategory.Renewal or ObligationCategory.Payment or ObligationCategory.Penalties
            => ObligationPriority.High,
        ObligationCategory.Pricing or ObligationCategory.Delivery or ObligationCategory.Sla or ObligationCategory.Reporting
            or ObligationCategory.Compliance or ObligationCategory.Insurance
            => ObligationPriority.Medium,
        _ => ObligationPriority.Low
    };

    /// <summary>The same duty in another version: the same category and the same sentence.</summary>
    public string MatchKey => $"{Category}|{string.Join(' ', Evidence.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))}";

    /// <summary>A reviewer's corrections; the date is given when it is approved.</summary>
    public void Edit(
        string title,
        string? description,
        ObligationCategory category,
        ObligationPriority priority,
        ResponsibleParty responsibleParty,
        ObligationRecurrence recurrence
    )
    {
        EnsureOpen();
        Title = Check.Length(Check.NotNullOrWhiteSpace(title, nameof(title)).Trim(), nameof(title), ObligationProposalConstants.TitleMaxLength)!;
        Description = Check.Length(description.TrimToNull(), nameof(description), ObligationProposalConstants.DescriptionMaxLength);
        Category = Defined(category);
        Priority = Defined(priority);
        ResponsibleParty = Defined(responsibleParty);
        Recurrence = Defined(recurrence);
    }

    public void Flag(Guid userId, string? note, DateTime now)
    {
        EnsureOpen();
        Status = ObligationProposalStatus.NeedsReview;
        Review(userId, note, now);
    }

    public void Reject(Guid userId, string? note, DateTime now)
    {
        EnsureOpen();
        Status = ObligationProposalStatus.Rejected;
        Review(userId, note, now);
    }

    public void Approve(Guid userId, Guid obligationId, DateTime now)
    {
        EnsureOpen();
        Status = ObligationProposalStatus.Approved;
        ObligationId = Check.NotDefaultOrNull<Guid>(obligationId, nameof(obligationId));
        Review(userId, ReviewNote, now);
    }

    /// <summary>The obligation it became was deleted: the suggestion can be decided again.</summary>
    public void Reopen()
    {
        if (Status != ObligationProposalStatus.Approved)
        {
            return;
        }

        Status = ObligationProposalStatus.Pending;
        ObligationId = null;
        IsCarriedOver = false;
    }

    /// <summary>A newer version was read before anybody decided: its own suggestions take over.</summary>
    public void Supersede()
    {
        if (IsOpen)
        {
            Status = ObligationProposalStatus.Superseded;
        }
    }

    /// <summary>
    /// The same clause was approved or rejected in an earlier version: the decision stands, the obligation it became
    /// is not changed (a changed clause is a new suggestion and is reviewed again).
    /// </summary>
    public void CarryOver(ObligationProposal earlier)
    {
        if (earlier.Status is not (ObligationProposalStatus.Approved or ObligationProposalStatus.Rejected))
        {
            return;
        }

        Status = earlier.Status;
        ObligationId = earlier.ObligationId;
        Title = earlier.Title;
        Description = earlier.Description;
        Category = earlier.Category;
        Priority = earlier.Priority;
        ResponsibleParty = earlier.ResponsibleParty;
        ReviewedByUserId = earlier.ReviewedByUserId;
        ReviewedAt = earlier.ReviewedAt;
        ReviewNote = earlier.ReviewNote;
        IsCarriedOver = true;
    }

    private void Review(Guid userId, string? note, DateTime now)
    {
        ReviewedByUserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        ReviewedAt = now;
        ReviewNote = Check.Length(note.TrimToNull(), nameof(note), ObligationProposalConstants.NoteMaxLength);
    }

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new BusinessException(ExceptionCodes.ObligationProposal.AlreadyDecided);
        }
    }

    private static T Defined<T>(T value) where T : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));

    private static string? Cut(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
