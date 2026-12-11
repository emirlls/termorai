using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Calendars;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Obligations;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Obligations;

/// <summary>
/// Something a party has to do by a date under a contract, with the person responsible and whether it was done.
/// A derived obligation is computed from the contract fields; a manual one is entered by a person and may be counted
/// from a contract date. When the fields call for another date, or no longer give the deadline, the change waits as
/// <see cref="PendingChange"/> until a person accepts or declines it; a declined change is not asked again.
/// </summary>
public class Obligation : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }

    /// <summary>The version whose fields a derived obligation was computed from.</summary>
    public Guid? DocumentVersionId { get; private set; }

    public ObligationKind Kind { get; private set; }
    public ObligationSource Source { get; private set; }

    /// <summary>Set for manual obligations; a derived one is named after its kind by the client.</summary>
    public string? Title { get; private set; }

    public string? Description { get; private set; }

    /// <summary>The date the rules or the person gave, before <see cref="BusinessDayRule"/> moves it.</summary>
    public DateOnly ScheduledDate { get; private set; }

    /// <summary>The date to meet: <see cref="ScheduledDate"/> moved off weekends and holidays when the rule says so.</summary>
    public DateOnly DueDate { get; private set; }

    public BusinessDayRule BusinessDayRule { get; private set; }

    /// <summary>What a manual obligation's date is counted from; <see cref="ObligationAnchor.FixedDate"/> otherwise.</summary>
    public ObligationAnchor Anchor { get; private set; }

    /// <summary>Signed offset from the anchor in <see cref="OffsetUnit"/>; negative is before it.</summary>
    public int OffsetValue { get; private set; }

    public ObligationOffsetUnit OffsetUnit { get; private set; }

    public ObligationRecurrence Recurrence { get; private set; }
    public int ReminderDaysBefore { get; private set; }
    public ObligationCategory Category { get; private set; }
    public ObligationPriority Priority { get; private set; }
    public ResponsibleParty ResponsibleParty { get; private set; }

    /// <summary>The AI suggestion a person approved into this obligation.</summary>
    public Guid? ProposalId { get; private set; }

    /// <summary>The contract's sentence the obligation comes from, and where it is.</summary>
    public string? SourceExcerpt { get; private set; }

    public string? SourceClauseNumber { get; private set; }
    public int? SourcePageNumber { get; private set; }
    public Guid? SourceChunkId { get; private set; }
    public ObligationStatus Status { get; private set; }

    private readonly List<ObligationAssignee> _assignees = [];

    /// <summary>The people responsible; nobody means the contract owner.</summary>
    public IReadOnlyCollection<ObligationAssignee> Assignees => _assignees;

    /// <summary>Comma-separated field keys a derived obligation was computed from.</summary>
    public string? SourceFieldKeys { get; private set; }

    /// <summary>Every source field was confirmed or corrected by a person.</summary>
    public bool IsHumanVerified { get; private set; }

    public Guid? CompletedByUserId { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? CompletionNote { get; private set; }

    /// <summary>The due date the "due soon" reminder was sent for; a new due date gets a new reminder.</summary>
    public DateOnly? RemindedForDueDate { get; private set; }

    /// <summary>The due date the "overdue" notice was sent for.</summary>
    public DateOnly? OverdueNotifiedForDueDate { get; private set; }

    public ObligationChangeKind? PendingChangeKind { get; private set; }
    public DateOnly? PendingScheduledDate { get; private set; }

    /// <summary>When the fields first called for the pending change.</summary>
    public DateTime? PendingChangeDetectedAt { get; private set; }

    public ObligationChangeKind? DeclinedChangeKind { get; private set; }
    public DateOnly? DeclinedScheduledDate { get; private set; }

    protected Obligation()
    {
    }

    private Obligation(Guid id, Guid tenantId, Guid documentId, ObligationKind kind, ObligationSource source, DateOnly dueDate, int reminderDaysBefore)
        : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        Kind = kind;
        Source = source;
        ScheduledDate = dueDate;
        DueDate = dueDate;
        ReminderDaysBefore = CheckReminderDays(reminderDaysBefore);
        Status = ObligationStatus.Open;
        Priority = ObligationPriority.Medium;
    }

    public static Obligation CreateDerived(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        ObligationKind kind,
        DateOnly dueDate,
        IReadOnlyCollection<string> sourceFieldKeys,
        bool isHumanVerified,
        int reminderDaysBefore
    )
    {
        if (kind == ObligationKind.Custom)
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        return new Obligation(id, tenantId, documentId, kind, ObligationSource.Derived, dueDate, reminderDaysBefore)
        {
            DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId)),
            SourceFieldKeys = JoinKeys(sourceFieldKeys),
            IsHumanVerified = isHumanVerified,
            Category = kind == ObligationKind.ContractExpiry ? ObligationCategory.Renewal : ObligationCategory.Termination,
            Priority = ObligationPriority.High
        };
    }

    /// <param name="scheduledDate">The fixed date, or what <paramref name="schedule"/> gave from the contract.</param>
    public static Obligation CreateManual(
        Guid id,
        Guid tenantId,
        Guid documentId,
        string title,
        string? description,
        ObligationSchedule schedule,
        DateOnly scheduledDate,
        BusinessDayRule businessDayRule,
        ObligationRecurrence recurrence,
        int reminderDaysBefore,
        WorkCalendar calendar
    )
    {
        var obligation = new Obligation(id, tenantId, documentId, ObligationKind.Custom, ObligationSource.Manual, scheduledDate, reminderDaysBefore);
        obligation.SetDetails(title, description, recurrence);
        obligation.Reschedule(schedule, scheduledDate, businessDayRule, calendar);
        return obligation;
    }

    /// <summary>A suggestion a person approved: edited like a manual obligation, linked to its clause.</summary>
    public static Obligation CreateFromProposal(
        Guid id,
        ObligationProposal proposal,
        string title,
        string? description,
        ObligationSchedule schedule,
        DateOnly scheduledDate,
        BusinessDayRule businessDayRule,
        ObligationRecurrence recurrence,
        int reminderDaysBefore,
        WorkCalendar calendar
    )
    {
        var obligation = CreateManual(id, proposal.TenantId!.Value, proposal.DocumentId, title, description, schedule, scheduledDate,
            businessDayRule, recurrence, reminderDaysBefore, calendar);
        obligation.Source = ObligationSource.Proposal;
        obligation.ProposalId = proposal.Id;
        obligation.DocumentVersionId = proposal.DocumentVersionId;
        obligation.SourceExcerpt = proposal.Evidence;
        obligation.SourceClauseNumber = proposal.ClauseNumber;
        obligation.SourcePageNumber = proposal.PageNumber;
        obligation.SourceChunkId = proposal.ChunkId;
        return obligation;
    }

    public bool IsDerived => Source == ObligationSource.Derived;

    /// <summary>What the contract fields call for and a person has not decided yet.</summary>
    public ObligationChange? PendingChange =>
        PendingChangeKind is { } kind ? new ObligationChange(kind, PendingScheduledDate) : null;

    private ObligationChange? DeclinedChange =>
        DeclinedChangeKind is { } kind ? new ObligationChange(kind, DeclinedScheduledDate) : null;

    /// <summary>What it is about, how much it matters and which side must act; derived obligations too.</summary>
    public void Classify(ObligationCategory category, ObligationPriority priority, ResponsibleParty responsibleParty)
    {
        if (!Enum.IsDefined(category) || !Enum.IsDefined(priority) || !Enum.IsDefined(responsibleParty))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        Category = category;
        Priority = priority;
        ResponsibleParty = responsibleParty;
    }

    public bool IsOverdue(DateOnly today) => Status == ObligationStatus.Open && DueDate < today;

    public IReadOnlyList<string> SourceFieldKeyList => SourceFieldKeys?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];

    public ObligationSchedule Schedule => new(Anchor, OffsetValue, OffsetUnit);

    public bool IsAssignedTo(Guid userId) => _assignees.Any(a => a.UserId == userId);

    public IReadOnlyList<Guid> AssigneeUserIds => _assignees.Select(a => a.UserId).ToList();

    /// <summary>The version and fields a derived obligation now follows; its date is not touched.</summary>
    public void RefreshSource(Guid documentVersionId, IReadOnlyCollection<string> sourceFieldKeys, bool isHumanVerified)
    {
        EnsureDerived();
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        SourceFieldKeys = JoinKeys(sourceFieldKeys);
        IsHumanVerified = isHumanVerified;
    }

    /// <summary>
    /// The contract fields give <paramref name="scheduledDate"/>. Only a derived obligation, or an open one counted
    /// from a contract date, follows the fields. The same date as now withdraws a pending change.
    /// </summary>
    /// <returns>Whether a new change waits for a person.</returns>
    public bool ProposeReschedule(DateOnly scheduledDate, DateTime now)
    {
        if (!FollowsFields)
        {
            return false;
        }

        if (scheduledDate == ScheduledDate)
        {
            ClearPendingChange();
            return false;
        }

        return Propose(ObligationChange.Reschedule(scheduledDate), now);
    }

    /// <summary>The fields no longer give this derived deadline. A completed or dismissed one is kept as a record.</summary>
    /// <returns>Whether a new change waits for a person.</returns>
    public bool ProposeRemoval(DateTime now) =>
        IsDerived && Status == ObligationStatus.Open && Propose(ObligationChange.Remove(), now);

    /// <summary>
    /// A person accepted the pending change. A new date is a new deadline: it is reminded again and, when the derived
    /// obligation had been completed or dismissed, opened again. A removal is carried out by the caller.
    /// </summary>
    /// <returns>The change that was accepted.</returns>
    public ObligationChange AcceptChange(WorkCalendar calendar)
    {
        var change = PendingChange ?? throw new BusinessException(ExceptionCodes.Obligation.NoPendingChange);
        ClearPendingChange();
        DeclinedChangeKind = null;
        DeclinedScheduledDate = null;
        if (change.Kind == ObligationChangeKind.Reschedule)
        {
            ScheduledDate = change.ScheduledDate!.Value;
            if (ApplyDueDate(calendar.Adjust(ScheduledDate, BusinessDayRule)) && Status != ObligationStatus.Open)
            {
                Status = ObligationStatus.Open;
                ClearCompletion();
            }
        }

        return change;
    }

    /// <summary>A person keeps the current date; the same change is not asked again.</summary>
    public void DeclineChange()
    {
        var change = PendingChange ?? throw new BusinessException(ExceptionCodes.Obligation.NoPendingChange);
        DeclinedChangeKind = change.Kind;
        DeclinedScheduledDate = change.ScheduledDate;
        ClearPendingChange();
    }

    /// <summary>A derived obligation follows the fields; a manual one only while open and counted from a contract date.</summary>
    private bool FollowsFields => IsDerived || (Schedule.IsRelative && Status == ObligationStatus.Open);

    private bool Propose(ObligationChange change, DateTime now)
    {
        if (change == DeclinedChange)
        {
            ClearPendingChange();
            return false;
        }

        if (change == PendingChange)
        {
            return false;
        }

        PendingChangeKind = change.Kind;
        PendingScheduledDate = change.ScheduledDate;
        PendingChangeDetectedAt = now;
        return true;
    }

    private void ClearPendingChange()
    {
        PendingChangeKind = null;
        PendingScheduledDate = null;
        PendingChangeDetectedAt = null;
    }

    /// <summary>Title and recurrence belong to manual obligations; the reminder and description to both.</summary>
    public void Update(string? title, string? description, ObligationRecurrence? recurrence, int reminderDaysBefore)
    {
        if (IsDerived)
        {
            if (title is not null || recurrence is not null)
            {
                throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
            }

            Description = Check.Length(description.TrimToNull(), nameof(description), ObligationConstants.DescriptionMaxLength);
        }
        else
        {
            // The caller reschedules a manual obligation right after, which checks recurrence and schedule together.
            SetDetails(title ?? Title!, description, recurrence ?? Recurrence);
        }

        if (reminderDaysBefore != ReminderDaysBefore)
        {
            ReminderDaysBefore = CheckReminderDays(reminderDaysBefore);
            RemindedForDueDate = null;
        }
    }

    /// <summary>A manual obligation's date: fixed, or counted from a contract date (then it does not recur).</summary>
    public void Reschedule(ObligationSchedule schedule, DateOnly scheduledDate, BusinessDayRule businessDayRule, WorkCalendar calendar)
    {
        if (IsDerived)
        {
            throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
        }

        if (!Enum.IsDefined(schedule.Anchor) || !Enum.IsDefined(schedule.Unit)
            || Math.Abs(schedule.Offset) > ObligationConstants.MaxOffset)
        {
            throw new ArgumentOutOfRangeException(nameof(schedule));
        }

        Anchor = schedule.Anchor;
        OffsetValue = schedule.IsRelative ? schedule.Offset : 0;
        OffsetUnit = schedule.IsRelative ? schedule.Unit : ObligationOffsetUnit.Days;
        EnsureRecurrenceFitsSchedule();
        ScheduledDate = scheduledDate;
        BusinessDayRule = CheckRule(businessDayRule);
        // A person set the date themselves: what the fields called for before is no longer a question.
        ClearPendingChange();
        DeclinedChangeKind = null;
        DeclinedScheduledDate = null;
        ApplyDueDate(calendar.Adjust(scheduledDate, BusinessDayRule));
    }

    /// <summary>Derived obligations keep their date but may be kept to business days too.</summary>
    public void ChangeBusinessDayRule(BusinessDayRule businessDayRule, WorkCalendar calendar)
    {
        BusinessDayRule = CheckRule(businessDayRule);
        Realign(calendar);
    }

    /// <summary>The holidays changed: an open obligation kept to business days may move.</summary>
    public bool Realign(WorkCalendar calendar) =>
        Status == ObligationStatus.Open && ApplyDueDate(calendar.Adjust(ScheduledDate, BusinessDayRule));

    /// <returns>Whether the assignees changed; new assignees are reminded again.</returns>
    public bool SetAssignees(IReadOnlyCollection<Guid> userIds)
    {
        var wanted = userIds.Distinct().ToList();
        if (wanted.Count > ObligationConstants.MaxAssignees)
        {
            throw new BusinessException(ExceptionCodes.Obligation.TooManyAssignees)
                .WithData(ExceptionDataKeys.Max, ObligationConstants.MaxAssignees);
        }

        if (wanted.ToHashSet().SetEquals(_assignees.Select(a => a.UserId)))
        {
            return false;
        }

        _assignees.RemoveAll(a => !wanted.Contains(a.UserId));
        foreach (var userId in wanted.Where(id => !IsAssignedTo(id)))
        {
            _assignees.Add(new ObligationAssignee(Id, userId));
        }

        ResetReminders();
        return true;
    }

    /// <summary>A recurring obligation moves on to its next due date and stays open; the completion is kept.</summary>
    public void Complete(Guid userId, string? note, DateTime now, WorkCalendar calendar)
    {
        EnsureOpen();
        CompletedByUserId = userId;
        CompletedAt = now;
        CompletionNote = Check.Length(note.TrimToNull(), nameof(note), ObligationConstants.NoteMaxLength);
        if (Recurrence == ObligationRecurrence.None)
        {
            Status = ObligationStatus.Completed;
            return;
        }

        ScheduledDate = NextDueDate(ScheduledDate, Recurrence);
        ApplyDueDate(calendar.Adjust(ScheduledDate, BusinessDayRule));
    }

    public void Dismiss(Guid userId, string? note, DateTime now)
    {
        EnsureOpen();
        Status = ObligationStatus.Dismissed;
        CompletedByUserId = userId;
        CompletedAt = now;
        CompletionNote = Check.Length(note.TrimToNull(), nameof(note), ObligationConstants.NoteMaxLength);
    }

    public void Reopen()
    {
        if (Status == ObligationStatus.Open)
        {
            throw new BusinessException(ExceptionCodes.Obligation.InvalidState);
        }

        Status = ObligationStatus.Open;
        ClearCompletion();
        ResetReminders();
    }

    /// <summary>The "due soon" reminder is due: open, inside the lead time, not sent yet for this date, not overdue.</summary>
    public bool NeedsReminder(DateOnly today) =>
        Status == ObligationStatus.Open
        && DueDate >= today
        && DueDate.DayNumber - today.DayNumber <= ReminderDaysBefore
        && RemindedForDueDate != DueDate;

    public bool NeedsOverdueNotice(DateOnly today) => IsOverdue(today) && OverdueNotifiedForDueDate != DueDate;

    public void MarkReminded() => RemindedForDueDate = DueDate;

    public void MarkOverdueNotified() => OverdueNotifiedForDueDate = DueDate;

    public static DateOnly NextDueDate(DateOnly dueDate, ObligationRecurrence recurrence) => recurrence switch
    {
        ObligationRecurrence.Monthly => dueDate.AddMonths(1),
        ObligationRecurrence.Quarterly => dueDate.AddMonths(3),
        ObligationRecurrence.Yearly => dueDate.AddYears(1),
        _ => dueDate
    };

    private void SetDetails(string title, string? description, ObligationRecurrence recurrence)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), ObligationConstants.TitleMaxLength).Trim();
        Description = Check.Length(description.TrimToNull(), nameof(description), ObligationConstants.DescriptionMaxLength);
        Recurrence = Enum.IsDefined(recurrence) ? recurrence : throw new ArgumentOutOfRangeException(nameof(recurrence));
    }

    /// <returns>Whether the due date changed; a new due date is reminded again.</returns>
    private bool ApplyDueDate(DateOnly dueDate)
    {
        if (dueDate == DueDate)
        {
            return false;
        }

        DueDate = dueDate;
        ResetReminders();
        return true;
    }

    /// <summary>A relative date follows the contract; a recurrence would be reset to its first date by every field change.</summary>
    private void EnsureRecurrenceFitsSchedule()
    {
        if (Anchor != ObligationAnchor.FixedDate && Recurrence != ObligationRecurrence.None)
        {
            throw new BusinessException(ExceptionCodes.Obligation.InvalidState);
        }
    }

    private static BusinessDayRule CheckRule(BusinessDayRule rule) =>
        Enum.IsDefined(rule) ? rule : throw new ArgumentOutOfRangeException(nameof(rule));

    private void EnsureDerived()
    {
        if (!IsDerived)
        {
            throw new BusinessException(ExceptionCodes.Obligation.InvalidState);
        }
    }

    private void EnsureOpen()
    {
        if (Status != ObligationStatus.Open)
        {
            throw new BusinessException(ExceptionCodes.Obligation.InvalidState);
        }
    }

    private void ClearCompletion()
    {
        CompletedByUserId = null;
        CompletedAt = null;
        CompletionNote = null;
    }

    private void ResetReminders()
    {
        RemindedForDueDate = null;
        OverdueNotifiedForDueDate = null;
    }

    private static int CheckReminderDays(int days) =>
        days is >= 0 and <= ObligationConstants.MaxReminderDays ? days : throw new ArgumentOutOfRangeException(nameof(days));

    private static string? JoinKeys(IReadOnlyCollection<string> keys)
    {
        var joined = string.Join(',', keys);
        return joined.Length == 0 ? null : Check.Length(joined, nameof(keys), ObligationConstants.SourceFieldKeysMaxLength);
    }
}
