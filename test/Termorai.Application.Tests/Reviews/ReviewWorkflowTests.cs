using System.Linq;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Reviews;
using Termorai.Enums;
using Termorai.Security;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Reviews;

public class ReviewWorkflowTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task A_collection_that_requires_review_opens_a_task_that_only_the_assignee_decides()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        await JoinAsync(WorkspaceA, TestUsers.Zeynep, WorkspaceRole.Reviewer);
        using var tenant = InWorkspace(WorkspaceA);

        ReviewTaskDto task;
        using (LoginAs(TestUsers.Ayse))
        {
            var collection = await CreateCollectionAsync(requiresReview: true);
            await CollectionAppService.SetMembersAsync(collection.Id, new Dtos.Collections.CollectionMembersUpdateDto([TestUsers.Mehmet.Id, TestUsers.Zeynep.Id]));
            var uploaded = await UploadAsync(collection.Id);
            task = (await ReviewTaskAppService.GetListAsync(new ReviewTaskListInput { DocumentId = uploaded.Document.Id })).Items.Single();
            task.Status.ShouldBe(ReviewTaskStatus.Draft);

            await ReviewTaskAppService.AssignAsync(task.Id, new ReviewTaskAssignDto(TestUsers.Mehmet.Id, null));
            await ReviewTaskAppService.TransitionAsync(task.Id, new ReviewTaskTransitionDto(ReviewTaskStatus.InReview, null));
        }

        using (LoginAs(TestUsers.Zeynep))
        {
            (await Should.ThrowAsync<BusinessException>(ReviewTaskAppService.TransitionAsync(task.Id, new ReviewTaskTransitionDto(ReviewTaskStatus.Approved, null))))
                .Code.ShouldBe(ExceptionCodes.ReviewTask.AssigneeOnly);
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            await ReviewTaskAppService.AddCommentAsync(task.Id, new ReviewCommentCreateDto("Ödeme maddesi uygun."));
            var approved = await ReviewTaskAppService.TransitionAsync(task.Id, new ReviewTaskTransitionDto(ReviewTaskStatus.Approved, "Onaylandı"));

            approved.Task.Status.ShouldBe(ReviewTaskStatus.Approved);
            approved.Comments.Count.ShouldBe(1);
            approved.History.Select(c => c.ToStatus).ShouldBe([ReviewTaskStatus.InReview, ReviewTaskStatus.Approved]);
        }
    }

    [Fact]
    public async Task A_task_cannot_be_assigned_to_someone_who_cannot_read_the_collection()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);

        var exception = await Should.ThrowAsync<BusinessException>(ReviewTaskAppService.CreateAsync(
            new ReviewTaskCreateDto(uploaded.Document.Id, "İnceleme", TestUsers.Mehmet.Id, null)));

        exception.Code.ShouldBe(ExceptionCodes.ReviewTask.AssigneeNotInWorkspace);
    }
}
