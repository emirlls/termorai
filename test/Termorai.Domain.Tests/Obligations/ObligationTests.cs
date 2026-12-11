using System;
using Termorai.Constants;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Obligations;

public class ObligationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2027, 3, 10);

    private static Obligation Manual(DateOnly due, ObligationRecurrence recurrence = ObligationRecurrence.None, int reminderDays = 7) =>
        Obligation.CreateManual(Guid.NewGuid(), TenantId, Guid.NewGuid(), "Aylık performans raporu", null, due, recurrence, reminderDays);

    private static Obligation Derived(DateOnly due) =>
        Obligation.CreateDerived(Guid.NewGuid(), TenantId, Guid.NewGuid(), Guid.NewGuid(), ObligationKind.ContractExpiry, due, ["EndDate"], false, 30);

    [Fact]
    public void A_recurring_obligation_moves_to_its_next_due_date_when_completed()
    {
        var obligation = Manual(new DateOnly(2027, 1, 31), ObligationRecurrence.Monthly);

        obligation.Complete(UserId, "Ocak raporu gönderildi", DateTime.UtcNow);

        obligation.Status.ShouldBe(ObligationStatus.Open);
        obligation.DueDate.ShouldBe(new DateOnly(2027, 2, 28));
        obligation.CompletionNote.ShouldBe("Ocak raporu gönderildi");
    }

    [Fact]
    public void A_one_off_obligation_is_completed_and_cannot_be_completed_twice()
    {
        var obligation = Manual(Today);
        obligation.Complete(UserId, null, DateTime.UtcNow);

        obligation.Status.ShouldBe(ObligationStatus.Completed);
        Should.Throw<BusinessException>(() => obligation.Complete(UserId, null, DateTime.UtcNow)).Code.ShouldBe(ExceptionCodes.Obligation.InvalidState);
    }

    [Fact]
    public void A_reminder_is_due_once_per_due_date_inside_the_lead_time()
    {
        var obligation = Manual(Today.AddDays(7), reminderDays: 7);
        Manual(Today.AddDays(8), reminderDays: 7).NeedsReminder(Today).ShouldBeFalse();

        obligation.NeedsReminder(Today).ShouldBeTrue();
        obligation.MarkReminded();
        obligation.NeedsReminder(Today).ShouldBeFalse();

        obligation.Update(null, null, Today.AddDays(5), null, 7);
        obligation.NeedsReminder(Today).ShouldBeTrue();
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
    public void A_derived_obligation_cannot_be_rescheduled_by_hand_but_follows_its_fields()
    {
        var obligation = Derived(Today.AddDays(40));
        obligation.Dismiss(UserId, "Yenilenmeyecek", DateTime.UtcNow);

        Should.Throw<BusinessException>(() => obligation.Update(null, null, Today.AddDays(50), null, 30))
            .Code.ShouldBe(ExceptionCodes.Obligation.DerivedNotEditable);

        obligation.ApplyDerived(Guid.NewGuid(), Today.AddDays(40), ["EndDate"], true);
        obligation.Status.ShouldBe(ObligationStatus.Dismissed);

        obligation.ApplyDerived(Guid.NewGuid(), Today.AddDays(400), ["EndDate"], true);
        obligation.Status.ShouldBe(ObligationStatus.Open);
        obligation.CompletionNote.ShouldBeNull();
        obligation.IsHumanVerified.ShouldBeTrue();
    }
}
