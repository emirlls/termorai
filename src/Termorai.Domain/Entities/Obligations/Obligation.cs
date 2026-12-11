using System;
using System.Collections.Generic;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Obligations;

/// <summary>
/// Something a party has to do by a date under a contract, with the person responsible and whether it was done.
/// A derived obligation is computed from the contract fields and follows them; a manual one is entered by a person.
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
    public DateOnly DueDate { get; private set; }
    public ObligationRecurrence Recurrence { get; private set; }
    public int ReminderDaysBefore { get; private set; }
    public ObligationStatus Status { get; private set; }
    public Guid? AssigneeUserId { get; private set; }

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
        DueDate = dueDate;
        ReminderDaysBefore = CheckReminderDays(reminderDaysBefore);
        Status = ObligationStatus.Open;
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
            IsHumanVerified = isHumanVerified
        };
    }

    public static Obligation CreateManual(
        Guid id,
        Guid tenantId,
        Guid documentId,
        string title,
        string? description,
        DateOnly dueDate,
        ObligationRecurrence recurrence,
        int reminderDaysBefore
    )
    {
        var obligation = new Obligation(id, tenantId, documentId, ObligationKind.Custom, ObligationSource.Manual, dueDate, reminderDaysBefore);
        obligation.SetDetails(title, description, dueDate, recurrence);
        return obligation;
    }

    public bool IsDerived => Source == ObligationSource.Derived;

    public bool IsOverdue(DateOnly today) => Status == ObligationStatus.Open && DueDate < today;

    public IReadOnlyList<string> SourceFieldKeyList => SourceFieldKeys?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];

    /// <summary>
    /// The fields of a newer version or a reviewed field gave a result. A new due date is a new deadline: it is
    /// reminded again and, when it had been completed or dismissed, opened again.
    /// </summary>
    public void ApplyDerived(Guid documentVersionId, DateOnly dueDate, IReadOnlyCollection<string> sourceFieldKeys, bool isHumanVerified)
    {
        EnsureDerived();
        DocumentVersionId = documentVersionId;
        SourceFieldKeys = JoinKeys(sourceFieldKeys);
        IsHumanVerified = isHumanVerified;
        if (dueDate == DueDate)
        {
            return;
        }

        DueDate = dueDate;
        ResetReminders();
        if (Status != ObligationStatus.Open)
        {
            Status = ObligationStatus.Open;
            ClearCompletion();
        }
    }

    /// <summary>Title, due date and recurrence belong to manual obligations; the reminder and description to both.</summary>
    public void Update(string? title, string? description, DateOnly? dueDate, ObligationRecurrence? recurrence, int reminderDaysBefore)
    {
        if (IsDerived)
        {
            if (title is not null || recurrence is not null || (dueDate is { } date && date != DueDate))
            {
                throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
            }

            Description = Check.Length(description.TrimToNull(), nameof(description), ObligationConstants.DescriptionMaxLength);
        }
        else
        {
            SetDetails(title ?? Title!, description, dueDate ?? DueDate, recurrence ?? Recurrence);
        }

        if (reminderDaysBefore != ReminderDaysBefore)
        {
            ReminderDaysBefore = CheckReminderDays(reminderDaysBefore);
            RemindedForDueDate = null;
        }
    }

    public void Assign(Guid? assigneeUserId)
    {
        if (assigneeUserId == AssigneeUserId)
        {
            return;
        }

        AssigneeUserId = assigneeUserId;
        ResetReminders();
    }

    /// <summary>A recurring obligation moves on to its next due date and stays open; the completion is kept.</summary>
    public void Complete(Guid userId, string? note, DateTime now)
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

        DueDate = NextDueDate(DueDate, Recurrence);
        ResetReminders();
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

    private void SetDetails(string title, string? description, DateOnly dueDate, ObligationRecurrence recurrence)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), ObligationConstants.TitleMaxLength).Trim();
        Description = Check.Length(description.TrimToNull(), nameof(description), ObligationConstants.DescriptionMaxLength);
        Recurrence = Enum.IsDefined(recurrence) ? recurrence : throw new ArgumentOutOfRangeException(nameof(recurrence));
        if (dueDate != DueDate)
        {
            DueDate = dueDate;
            ResetReminders();
        }
    }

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
