using System;
using Termorai.Calendars;
using Termorai.Constants;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Models.Obligations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Obligations;

public class ObligationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2027, 3, 10);
    private static readonly WorkCalendar Calendar = WorkCalendar.WeekendsOnly;

    private static Obligation Manual(
        DateOnly due,
        ObligationRecurrence recurrence = ObligationRecurrence.None,
        int reminderDays = 7,
        BusinessDayRule rule = BusinessDayRule.None,
        WorkCalendar? calendar = null
    ) =>
        Obligation.CreateManual(Guid.NewGuid(), TenantId, Guid.NewGuid(), "Aylık performans raporu", null, ObligationSchedule.Fixed, due, rule,
            recurrence, reminderDays, calendar ?? Calendar);

    private static Obligation Derived(DateOnly due) =>
        Obligation.CreateDerived(Guid.NewGuid(), TenantId, Guid.NewGuid(), Guid.NewGuid(), ObligationKind.ContractExpiry, due, ["EndDate"], false, 30);

    [Fact]
    public void A_recurring_obligation_moves_to_its_next_due_date_when_completed()
    {
        var obligation = Manual(new DateOnly(2027, 1, 31), ObligationRecurrence.Monthly);

        obligation.Complete(UserId, "Ocak raporu gönderildi", DateTime.UtcNow, Calendar);

        obligation.Status.ShouldBe(ObligationStatus.Open);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 2, 28));
        obligation.CompletionNote.ShouldBe("Ocak raporu gönderildi");
    }

    [Fact]
    public void A_recurring_obligation_kept_to_business_days_counts_on_from_its_scheduled_date()
    {
        // 2027-05-01 is a Saturday and a holiday; the next business day is Monday 2027-05-03.
        var calendar = new WorkCalendar([new DateOnly(2027, 5, 3)]);
        var obligation = Manual(new DateOnly(2027, 5, 1), ObligationRecurrence.Monthly, rule: BusinessDayRule.NextBusinessDay, calendar: calendar);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 5, 4));

        obligation.Complete(UserId, null, DateTime.UtcNow, calendar);

        obligation.ScheduledDate.ShouldBe(new DateOnly(2027, 6, 1));
        obligation.DueDate.ShouldBe(new DateOnly(2027, 6, 1));
    }

    [Fact]
    public void A_one_off_obligation_is_completed_and_cannot_be_completed_twice()
    {
        var obligation = Manual(Today);
        obligation.Complete(UserId, null, DateTime.UtcNow, Calendar);

        obligation.Status.ShouldBe(ObligationStatus.Completed);
        Should.Throw<BusinessException>(() => obligation.Complete(UserId, null, DateTime.UtcNow, Calendar))
            .Code.ShouldBe(ExceptionCodes.Obligation.InvalidState);
    }

    [Fact]
    public void A_reminder_is_due_once_per_due_date_inside_the_lead_time()
    {
        var obligation = Manual(Today.AddDays(7), reminderDays: 7);
        Manual(Today.AddDays(8), reminderDays: 7).NeedsReminder(Today).ShouldBeFalse();

        obligation.NeedsReminder(Today).ShouldBeTrue();
        obligation.MarkReminded();
        obligation.NeedsReminder(Today).ShouldBeFalse();

        obligation.Reschedule(ObligationSchedule.Fixed, Today.AddDays(5), BusinessDayRule.None, Calendar);
        obligation.NeedsReminder(Today).ShouldBeTrue();
    }

    [Fact]
    public void New_assignees_are_reminded_again()
    {
        var obligation = Manual(Today.AddDays(3));
        obligation.MarkReminded();

        obligation.SetAssignees([UserId, UserId]).ShouldBeTrue();
        obligation.AssigneeUserIds.ShouldBe([UserId]);
        obligation.NeedsReminder(Today).ShouldBeTrue();
        obligation.MarkReminded();
        obligation.SetAssignees([UserId]).ShouldBeFalse();
        obligation.NeedsReminder(Today).ShouldBeFalse();

        var tooMany = new Guid[ObligationConstants.MaxAssignees + 1];
        for (var i = 0; i < tooMany.Length; i++)
        {
            tooMany[i] = Guid.NewGuid();
        }

        Should.Throw<BusinessException>(() => obligation.SetAssignees(tooMany)).Code.ShouldBe(ExceptionCodes.Obligation.TooManyAssignees);
    }

    [Fact]
    public void An_overdue_notice_is_due_once_after_the_due_date()
    {
        var obligation = Manual(Today.AddDays(-1));

        obligation.IsOverdue(Today).ShouldBeTrue();
        obligation.NeedsReminder(Today).ShouldBeFalse();
        obligation.NeedsOverdueNotice(Today).ShouldBeTrue();
        obligation.MarkOverdueNotified();
        obligation.NeedsOverdueNotice(Today).ShouldBeFalse();
    }

    [Fact]
    public void A_derived_obligation_cannot_be_rescheduled_by_hand_but_its_fields_propose_a_new_date()
    {
        var obligation = Derived(Today.AddDays(40));
        obligation.Dismiss(UserId, "Yenilenmeyecek", DateTime.UtcNow);

        Should.Throw<BusinessException>(() => obligation.Reschedule(ObligationSchedule.Fixed, Today.AddDays(50), BusinessDayRule.None, Calendar))
            .Code.ShouldBe(ExceptionCodes.Obligation.DerivedNotEditable);
        Should.Throw<BusinessException>(() => obligation.Update("Yeni ad", null, null, 30))
            .Code.ShouldBe(ExceptionCodes.Obligation.DerivedNotEditable);

        obligation.RefreshSource(Guid.NewGuid(), ["EndDate"], true);
        obligation.ProposeReschedule(Today.AddDays(40), DateTime.UtcNow).ShouldBeFalse();
        obligation.PendingChange.ShouldBeNull();
        obligation.IsHumanVerified.ShouldBeTrue();

        obligation.ProposeReschedule(Today.AddDays(400), DateTime.UtcNow).ShouldBeTrue();
        obligation.DueDate.ShouldBe(Today.AddDays(40));
        obligation.Status.ShouldBe(ObligationStatus.Dismissed);

        obligation.AcceptChange(Calendar).ShouldBe(ObligationChange.Reschedule(Today.AddDays(400)));
        obligation.DueDate.ShouldBe(Today.AddDays(400));
        obligation.Status.ShouldBe(ObligationStatus.Open);
        obligation.CompletionNote.ShouldBeNull();
        obligation.PendingChange.ShouldBeNull();
    }

    [Fact]
    public void A_declined_change_is_not_asked_again_but_a_different_one_is()
    {
        var obligation = Derived(Today.AddDays(40));
        obligation.ProposeReschedule(Today.AddDays(70), DateTime.UtcNow).ShouldBeTrue();
        obligation.ProposeReschedule(Today.AddDays(70), DateTime.UtcNow).ShouldBeFalse();

        obligation.DeclineChange();
        obligation.PendingChange.ShouldBeNull();
        obligation.DueDate.ShouldBe(Today.AddDays(40));
        obligation.ProposeReschedule(Today.AddDays(70), DateTime.UtcNow).ShouldBeFalse();
        obligation.PendingChange.ShouldBeNull();

        obligation.ProposeReschedule(Today.AddDays(90), DateTime.UtcNow).ShouldBeTrue();
        obligation.PendingChange.ShouldBe(ObligationChange.Reschedule(Today.AddDays(90)));

        // The fields gave the current date back: nothing is left to decide.
        obligation.ProposeReschedule(Today.AddDays(40), DateTime.UtcNow).ShouldBeFalse();
        obligation.PendingChange.ShouldBeNull();
        Should.Throw<BusinessException>(() => obligation.AcceptChange(Calendar)).Code.ShouldBe(ExceptionCodes.Obligation.NoPendingChange);
    }

    [Fact]
    public void Only_an_open_derived_obligation_is_proposed_for_removal()
    {
        var open = Derived(Today.AddDays(40));
        open.ProposeRemoval(DateTime.UtcNow).ShouldBeTrue();
        open.AcceptChange(Calendar).Kind.ShouldBe(ObligationChangeKind.Remove);

        var completed = Derived(Today.AddDays(40));
        completed.Complete(UserId, null, DateTime.UtcNow, Calendar);
        completed.ProposeRemoval(DateTime.UtcNow).ShouldBeFalse();
    }

    [Fact]
    public void A_derived_notice_kept_to_business_days_moves_before_a_weekend_and_with_new_holidays()
    {
        // Sunday 2027-03-14 → Friday 2027-03-12; a holiday on that Friday → Thursday.
        var obligation = Derived(new DateOnly(2027, 3, 14));
        obligation.ChangeBusinessDayRule(BusinessDayRule.PreviousBusinessDay, Calendar);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 3, 12));
        obligation.ScheduledDate.ShouldBe(new DateOnly(2027, 3, 14));

        obligation.Realign(new WorkCalendar([new DateOnly(2027, 3, 12)])).ShouldBeTrue();
        obligation.DueDate.ShouldBe(new DateOnly(2027, 3, 11));
    }

    [Fact]
    public void A_relative_obligation_is_proposed_its_new_contract_date_while_open_and_does_not_recur()
    {
        var schedule = new ObligationSchedule(ObligationAnchor.EndDate, -10, ObligationOffsetUnit.BusinessDays);
        var end = new DateOnly(2027, 6, 30); // Wednesday
        var obligation = Obligation.CreateManual(Guid.NewGuid(), TenantId, Guid.NewGuid(), "Teslim tutanağı", null, schedule,
            schedule.Resolve(end, Calendar), BusinessDayRule.None, ObligationRecurrence.None, 7, Calendar);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 6, 16));

        obligation.ProposeReschedule(schedule.Resolve(new DateOnly(2027, 7, 30), Calendar), DateTime.UtcNow).ShouldBeTrue();
        obligation.DueDate.ShouldBe(new DateOnly(2027, 6, 16));
        obligation.AcceptChange(Calendar);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 7, 16));

        obligation.Complete(UserId, null, DateTime.UtcNow, Calendar);
        obligation.ProposeReschedule(schedule.Resolve(new DateOnly(2027, 9, 30), Calendar), DateTime.UtcNow).ShouldBeFalse();
        obligation.DueDate.ShouldBe(new DateOnly(2027, 7, 16));

        Should.Throw<BusinessException>(() => Obligation.CreateManual(Guid.NewGuid(), TenantId, Guid.NewGuid(), "Aylık", null, schedule, end,
            BusinessDayRule.None, ObligationRecurrence.Monthly, 7, Calendar)).Code.ShouldBe(ExceptionCodes.Obligation.InvalidState);
    }
}
