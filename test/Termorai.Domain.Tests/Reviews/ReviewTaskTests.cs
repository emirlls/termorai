using System;
using Termorai.Constants;
using Termorai.Entities.Reviews;
using Termorai.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Reviews;

public class ReviewTaskTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Manager = Guid.NewGuid();
    private static readonly Guid Reviewer = Guid.NewGuid();

    private static ReviewTask NewTask(Guid? assignee = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Hizmet sözleşmesi incelemesi", assignee, null);

    [Fact]
    public void A_review_cannot_start_without_an_assignee()
    {
        var task = NewTask();

        Should.Throw<BusinessException>(() => task.TransitionTo(ReviewTaskStatus.InReview, Manager, null, Now, Guid.NewGuid()))
            .Code.ShouldBe(ExceptionCodes.ReviewTask.AssigneeRequired);
    }

    [Fact]
    public void Only_the_assignee_can_approve_and_every_change_is_recorded()
    {
        var task = NewTask(Reviewer);
        task.TransitionTo(ReviewTaskStatus.InReview, Manager, null, Now, Guid.NewGuid());

        Should.Throw<BusinessException>(() => task.TransitionTo(ReviewTaskStatus.Approved, Manager, null, Now, Guid.NewGuid()))
            .Code.ShouldBe(ExceptionCodes.ReviewTask.AssigneeOnly);

        task.TransitionTo(ReviewTaskStatus.Approved, Reviewer, "Uygun", Now, Guid.NewGuid());

        task.Status.ShouldBe(ReviewTaskStatus.Approved);
        task.StateChanges.Count.ShouldBe(2);
    }

    [Fact]
    public void Transitions_outside_the_workflow_are_rejected()
    {
        var task = NewTask(Reviewer);

        Should.Throw<BusinessException>(() => task.TransitionTo(ReviewTaskStatus.Approved, Reviewer, null, Now, Guid.NewGuid()))
            .Code.ShouldBe(ExceptionCodes.ReviewTask.InvalidTransition);
    }
}
