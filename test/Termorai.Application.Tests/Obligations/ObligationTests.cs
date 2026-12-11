using System;
using System.Linq;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Extraction;
using Termorai.Dtos.Obligations;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.LiveUpdates;
using Termorai.Obligations;
using Termorai.Security;
using Termorai.Services.Obligations;
using Shouldly;
using Volo.Abp;
using Termorai.Permissions;
using Termorai.Permissions.Obligations;
using Xunit;

namespace Termorai.Obligations;

public class ObligationTests : TermoraiApplicationTestBase
{
    private IObligationAppService ObligationAppService => GetRequiredService<IObligationAppService>();
    private WorkFinishedRecorder Events => GetRequiredService<WorkFinishedRecorder>();

    private DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    /// <summary>An auto-renewing contract ending <paramref name="endInDays"/> days from now with the given notice period.</summary>
    private void ContractEndingIn(int endInDays, int noticeDays)
    {
        ExtractionProvider.Values[ContractFieldCatalog.Keys.EndDate] = (Today.AddDays(endInDays).ToString("yyyy-MM-dd"), 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.NoticePeriodDays] = (noticeDays.ToString(), 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.AutoRenewal] = ("true", 1);
    }

    [Fact]
    public async Task Processing_derives_the_deadlines_and_a_corrected_field_moves_them_once_a_person_accepts()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ContractEndingIn(120, 30);
        var collection = await CreateCollectionAsync();
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();

        var obligations = await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id);
        obligations.Single(o => o.Kind == ObligationKind.ContractExpiry).DueDate.ShouldBe(Today.AddDays(120));
        var notice = obligations.Single(o => o.Kind == ObligationKind.RenewalNoticeDeadline);
        notice.DueDate.ShouldBe(Today.AddDays(90));
        notice.Source.ShouldBe(ObligationSource.Derived);
        notice.IsHumanVerified.ShouldBeFalse();

        var field = (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.NoticePeriodDays);
        await ExtractionAppService.ReviewFieldAsync(field.Id, new FieldReviewDto(FieldReviewAction.Correct, "60", "Ek protokol"));

        var waiting = (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Single(o => o.Kind == ObligationKind.RenewalNoticeDeadline);
        waiting.DueDate.ShouldBe(Today.AddDays(90));
        waiting.PendingChange.ShouldNotBeNull();
        waiting.PendingChange.Kind.ShouldBe(ObligationChangeKind.Reschedule);
        waiting.PendingChange.ScheduledDate.ShouldBe(Today.AddDays(60));
        (await ObligationAppService.GetListAsync(new ObligationListInput { PendingChangeOnly = true })).Items.Select(o => o.Id).ShouldBe([notice.Id]);
        (await DashboardAppService.GetAsync()).PendingObligationChanges.ShouldBe(1);
        (await NotificationAppService.GetListAsync()).Items
            .ShouldContain(n => n.Kind == LiveEventKind.ObligationChanges && n.SubjectId == uploaded.Document.Id);

        var accepted = await ObligationAppService.AcceptChangeAsync(notice.Id);
        accepted.Removed.ShouldBeFalse();
        accepted.Obligation!.Id.ShouldBe(notice.Id);
        accepted.Obligation.DueDate.ShouldBe(Today.AddDays(60));
        accepted.Obligation.PendingChange.ShouldBeNull();
        (await Should.ThrowAsync<BusinessException>(ObligationAppService.AcceptChangeAsync(notice.Id)))
            .Code.ShouldBe(ExceptionCodes.Obligation.NoPendingChange);

        var autoRenewal = (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.AutoRenewal);
        await ExtractionAppService.ReviewFieldAsync(autoRenewal.Id, new FieldReviewDto(FieldReviewAction.Correct, "false", null));
        var removal = (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Single(o => o.Kind == ObligationKind.RenewalNoticeDeadline);
        removal.PendingChange!.Kind.ShouldBe(ObligationChangeKind.Remove);

        (await ObligationAppService.AcceptChangeAsync(notice.Id)).Removed.ShouldBeTrue();
        (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Select(o => o.Kind).ShouldBe([ObligationKind.ContractExpiry]);
    }

    [Fact]
    public async Task A_declined_change_keeps_the_date_and_is_not_asked_again()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ContractEndingIn(120, 30);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();
        var fields = (await ExtractionAppService.GetAsync(uploaded.Document.Id, null)).Fields;
        var expiry = (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Single(o => o.Kind == ObligationKind.ContractExpiry);

        var endDate = fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate);
        await ExtractionAppService.ReviewFieldAsync(endDate.Id, new FieldReviewDto(FieldReviewAction.Correct, Today.AddDays(200).ToString("yyyy-MM-dd"), null));
        var kept = await ObligationAppService.DeclineChangeAsync(expiry.Id);
        kept.DueDate.ShouldBe(Today.AddDays(120));
        kept.PendingChange.ShouldBeNull();

        // Another review of the same fields does not bring the declined change back.
        var notice = fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.NoticePeriodDays);
        await ExtractionAppService.ReviewFieldAsync(notice.Id, new FieldReviewDto(FieldReviewAction.Confirm, null, null));
        var after = (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Single(o => o.Id == expiry.Id);
        after.PendingChange.ShouldBeNull();
        after.DueDate.ShouldBe(Today.AddDays(120));
    }

    [Fact]
    public async Task Documents_analysed_before_obligations_existed_get_them_once()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ContractEndingIn(120, 30);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();
        var repository = GetRequiredService<Repositories.Obligations.IObligationRepository>();
        await WithUnitOfWorkAsync(async () =>
        {
            await repository.DeleteByDocumentAsync(uploaded.Document.Id);
            return true;
        });

        var backfiller = GetRequiredService<ObligationBackfiller>();
        for (var run = 0; run < 2; run++)
        {
            await WithUnitOfWorkAsync(async () =>
            {
                await backfiller.BackfillAsync();
                return true;
            });
        }

        (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task A_contract_that_already_ended_gets_no_deadlines()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ContractEndingIn(-200, 30);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();

        (await ObligationAppService.GetByDocumentAsync(uploaded.Document.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_manual_recurring_obligation_is_assigned_completed_and_listed()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        using var tenant = InWorkspace(WorkspaceA);
        ContractEndingIn(365, 30);

        ObligationDto created;
        using (LoginAs(TestUsers.Ayse))
        {
            var collection = await CreateCollectionAsync();
            await CollectionAppService.SetMembersAsync(collection.Id, new Dtos.Collections.CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
            var uploaded = await UploadAsync(collection.Id);
            await ProcessAllAsync();
            created = await ObligationAppService.CreateAsync(new ObligationCreateDto(
                uploaded.Document.Id, "Aylık SLA raporu", "Her ayın 5'ine kadar", Today.AddDays(5), ObligationAnchor.FixedDate, 0,
                ObligationOffsetUnit.Days, BusinessDayRule.None, ObligationRecurrence.Monthly, 3, [TestUsers.Mehmet.Id]));
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            var mine = await ObligationAppService.GetListAsync(new ObligationListInput { AssignedToMe = true });
            mine.Items.Single().Id.ShouldBe(created.Id);

            var completed = await ObligationAppService.UpdateStatusAsync(created.Id, new ObligationStatusUpdateDto(ObligationStatus.Completed, "Gönderildi"));
            completed.Status.ShouldBe(ObligationStatus.Open);
            completed.DueDate.ShouldBe(Today.AddDays(5).AddMonths(1));
            completed.CompletedByUserId.ShouldBe(TestUsers.Mehmet.Id);
        }

        using (LoginAs(TestUsers.Ayse))
        {
            var derived = (await ObligationAppService.GetListAsync(new ObligationListInput())).Items.First(o => o.Source == ObligationSource.Derived);
            (await Should.ThrowAsync<BusinessException>(ObligationAppService.DeleteAsync(derived.Id))).Code.ShouldBe(ExceptionCodes.Obligation.DerivedNotEditable);
            await ObligationAppService.DeleteAsync(created.Id);
        }
    }

    [Fact]
    public void Readers_only_see_reviewers_complete_and_contract_managers_manage_obligations()
    {
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reader).ShouldContain(ObligationPermissions.Default);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reader).ShouldNotContain(ObligationPermissions.Complete);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reviewer).ShouldContain(ObligationPermissions.Complete);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Reviewer).ShouldNotContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.ContractManager).ShouldContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.TenantAdmin).ShouldContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Auditor).ShouldBe(
            TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Auditor).Where(p => !p.StartsWith(ObligationPermissions.GroupName) || p == ObligationPermissions.Default));
    }

    [Fact]
    public async Task Reminders_reach_the_owner_once_and_overdue_obligations_are_counted()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ContractEndingIn(20, 10);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();

        var reminder = GetRequiredService<ObligationReminder>();
        var sent = await WithUnitOfWorkAsync(() => reminder.SendDueAsync());
        sent.ShouldBe(2);
        (await WithUnitOfWorkAsync(() => reminder.SendDueAsync())).ShouldBe(0);
        Events.Events.Count(e => e.Kind == LiveEventKind.ObligationDue && e.UserId == TestUsers.Ayse.Id && e.SubjectId == uploaded.Document.Id)
            .ShouldBe(2);

        Clock.Advance(TimeSpan.FromDays(12));
        (await WithUnitOfWorkAsync(() => reminder.SendDueAsync())).ShouldBe(1);
        Events.Events.Count(e => e.Kind == LiveEventKind.ObligationOverdue).ShouldBe(1);

        var dashboard = await DashboardAppService.GetAsync();
        dashboard.OverdueObligations.ShouldBe(1);
        dashboard.UpcomingObligations.Single().Kind.ShouldBe(ObligationKind.ContractExpiry);
        (await ObligationAppService.GetListAsync(new ObligationListInput { OverdueOnly = true })).Items.Single().Kind
            .ShouldBe(ObligationKind.RenewalNoticeDeadline);
    }
}
