using System;
using System.Linq;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Departments;
using Termorai.Dtos.Obligations;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Permissions;
using Termorai.Permissions.Documents;
using Termorai.Permissions.Obligations;
using Termorai.Repositories.Workspaces;
using Termorai.Security;
using Termorai.Services.Departments;
using Termorai.Services.Obligations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Obligations;

/// <summary>Ayşe manages contracts, Mehmet manages the finance department, Zeynep works in it.</summary>
public class DepartmentTests : TermoraiApplicationTestBase
{
    private IObligationAppService ObligationAppService => GetRequiredService<IObligationAppService>();
    private IDepartmentAppService DepartmentAppService => GetRequiredService<IDepartmentAppService>();

    private DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    private async Task<Guid> MembershipIdAsync(TestUser user) =>
        (await GetRequiredService<IWorkspaceMembershipRepository>().FindByUserIdAsync(user.Id))!.Id;

    /// <summary>Two contracts of a collection only Ayşe reads; the first belongs to finance.</summary>
    private async Task<(Guid Finance, Guid FinanceDocument, Guid OtherDocument)> ArrangeAsync()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.DepartmentManager);
        await JoinAsync(WorkspaceA, TestUsers.Zeynep, WorkspaceRole.Employee);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.EndDate] = (Today.AddDays(120).ToString("yyyy-MM-dd"), 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.NoticePeriodDays] = ("30", 1);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.AutoRenewal] = ("true", 1);

        using (InWorkspace(WorkspaceA))
        using (LoginAs(TestUsers.Ayse))
        {
            var finance = await DepartmentAppService.CreateAsync(new DepartmentSaveDto("Finans", null));
            await DepartmentAppService.SetMemberDepartmentAsync(await MembershipIdAsync(TestUsers.Mehmet), new DepartmentAssignDto(finance.Id));
            await DepartmentAppService.SetMemberDepartmentAsync(await MembershipIdAsync(TestUsers.Zeynep), new DepartmentAssignDto(finance.Id));
            var collection = await CreateCollectionAsync();
            var first = await UploadAsync(collection.Id, "finans.pdf", "Banka sözleşmesi");
            await ProcessAllAsync();
            var second = await UploadAsync(collection.Id, "bt.pdf", "Yazılım lisansı");
            await ProcessAllAsync();
            await DepartmentAppService.SetDocumentDepartmentAsync(first.Document.Id, new DepartmentAssignDto(finance.Id));
            return (finance.Id, first.Document.Id, second.Document.Id);
        }
    }

    [Fact]
    public async Task A_department_manager_sees_and_hands_out_only_the_department_obligations()
    {
        var (finance, financeDocument, otherDocument) = await ArrangeAsync();
        using var tenant = InWorkspace(WorkspaceA);

        Guid otherObligation;
        using (LoginAs(TestUsers.Ayse))
        {
            otherObligation = (await ObligationAppService.GetByDocumentAsync(otherDocument)).First().Id;
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            var visible = (await ObligationAppService.GetListAsync(new ObligationListInput())).Items;
            visible.ShouldNotBeEmpty();
            visible.ShouldAllBe(o => o.DocumentId == financeDocument && o.DepartmentId == finance);

            var assigned = await ObligationAppService.AssignAsync(visible[0].Id, new ObligationAssignDto([TestUsers.Zeynep.Id]));
            assigned.AssigneeUserIds.ShouldBe([TestUsers.Zeynep.Id]);

            (await Should.ThrowAsync<BusinessException>(ObligationAppService.AssignAsync(visible[0].Id, new ObligationAssignDto([TestUsers.Ayse.Id]))))
                .Code.ShouldBe(ExceptionCodes.Department.OutsideDepartment);
            (await Should.ThrowAsync<BusinessException>(ObligationAppService.AssignAsync(otherObligation, new ObligationAssignDto([TestUsers.Zeynep.Id]))))
                .Code.ShouldBe(ExceptionCodes.Obligation.NotFound);

            var report = await ObligationAppService.GetReportAsync();
            report.Rows.Single().DepartmentName.ShouldBe("Finans");
            report.Rows.Single().Open.ShouldBe(visible.Count);
        }
    }

    [Fact]
    public async Task An_employee_only_sees_and_completes_what_is_assigned_to_them()
    {
        var (_, financeDocument, _) = await ArrangeAsync();
        using var tenant = InWorkspace(WorkspaceA);

        Guid mine;
        using (LoginAs(TestUsers.Ayse))
        {
            mine = (await ObligationAppService.GetByDocumentAsync(financeDocument)).Single(o => o.Kind == ObligationKind.RenewalNoticeDeadline).Id;
            await ObligationAppService.AssignAsync(mine, new ObligationAssignDto([TestUsers.Zeynep.Id]));
        }

        using (LoginAs(TestUsers.Zeynep))
        {
            (await ObligationAppService.GetListAsync(new ObligationListInput())).Items.Select(o => o.Id).ShouldBe([mine]);
            (await ObligationAppService.GetByDocumentAsync(financeDocument)).Select(o => o.Id).ShouldBe([mine]);

            var done = await ObligationAppService.UpdateStatusAsync(mine, new ObligationStatusUpdateDto(ObligationStatus.Completed, "Banka bilgilendirildi"));
            done.Status.ShouldBe(ObligationStatus.Completed);
        }

        using (LoginAs(TestUsers.Ayse))
        {
            var report = await ObligationAppService.GetReportAsync();
            report.Rows.Single(r => r.DepartmentName == "Finans").Completed.ShouldBe(1);
            report.Rows.Single(r => r.DepartmentId == null).Open.ShouldBe(2);
        }
    }

    [Fact]
    public async Task Deleting_a_department_leaves_its_members_and_contracts_without_one()
    {
        var (finance, financeDocument, _) = await ArrangeAsync();
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);

        (await Should.ThrowAsync<BusinessException>(DepartmentAppService.CreateAsync(new DepartmentSaveDto(" finans ", null))))
            .Code.ShouldBe(ExceptionCodes.Department.NameTaken);
        (await DepartmentAppService.GetListAsync()).Single().MemberCount.ShouldBe(2);

        await DepartmentAppService.DeleteAsync(finance);

        (await DepartmentAppService.GetListAsync()).ShouldBeEmpty();
        (await DocumentAppService.GetAsync(financeDocument)).Document.DepartmentId.ShouldBeNull();
        (await GetRequiredService<IWorkspaceMembershipRepository>().FindByUserIdAsync(TestUsers.Zeynep.Id))!.DepartmentId.ShouldBeNull();
    }

    [Fact]
    public void Employees_read_no_contracts_and_department_managers_assign_but_do_not_manage()
    {
        var employee = TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.Employee);
        employee.ShouldContain(ObligationPermissions.Complete);
        employee.ShouldNotContain(DocumentPermissions.Default);
        employee.ShouldNotContain(ObligationPermissions.Assign);

        var manager = TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.DepartmentManager);
        manager.ShouldContain(ObligationPermissions.Assign);
        manager.ShouldNotContain(ObligationPermissions.Manage);
        TermoraiPermissions.GetWorkspaceRolePermissions(WorkspaceRole.ContractManager).ShouldContain(ObligationPermissions.Assign);
    }
}
