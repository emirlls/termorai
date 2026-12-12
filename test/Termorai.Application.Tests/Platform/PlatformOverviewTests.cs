using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Termorai.Dtos.Platform;
using Termorai.Entities.Audit;
using Termorai.Enums;
using Termorai.Repositories.Audit;
using Termorai.Security;
using Termorai.Services.Platform;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Xunit;

namespace Termorai.Platform;

/// <summary>The platform administrator sees every account and every workspace's actions; a workspace cannot reach these lists.</summary>
public class PlatformOverviewTests : TermoraiApplicationTestBase
{
    private IPlatformAuditAppService PlatformAudit => GetRequiredService<IPlatformAuditAppService>();
    private IPlatformUserAppService PlatformUsers => GetRequiredService<IPlatformUserAppService>();

    [Fact]
    public async Task The_audit_log_lists_the_actions_of_every_workspace_newest_first()
    {
        await RecordAsync(WorkspaceA, TestUsers.Ayse, AuditAction.DocumentUploaded, minutesAgo: 10);
        await RecordAsync(WorkspaceB, TestUsers.Mehmet, AuditAction.DocumentDownloaded, minutesAgo: 5);

        var all = await PlatformAudit.GetListAsync(new PlatformAuditEntryListInput());

        all.TotalCount.ShouldBe(2);
        all.Items.Select(e => e.WorkspaceId).ShouldBe([WorkspaceB, WorkspaceA]);
        all.Items[0].ActorUserName.ShouldBe($"{TestUsers.Mehmet.Name} {TestUsers.Mehmet.Surname}");
        all.Items[0].WorkspaceName.ShouldNotBeNullOrWhiteSpace();

        var onlyA = await PlatformAudit.GetListAsync(new PlatformAuditEntryListInput { WorkspaceId = WorkspaceA });
        onlyA.Items.ShouldHaveSingleItem().Action.ShouldBe(AuditAction.DocumentUploaded);
    }

    [Fact]
    public async Task The_platform_lists_cannot_be_read_from_inside_a_workspace()
    {
        using (InWorkspace(WorkspaceA))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => PlatformAudit.GetListAsync(new PlatformAuditEntryListInput()));
            await Should.ThrowAsync<AbpAuthorizationException>(() => PlatformUsers.GetListAsync(new PlatformUserListInput()));
        }
    }

    [Fact]
    public async Task Users_are_listed_with_the_workspaces_they_belong_to()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        await JoinAsync(WorkspaceB, TestUsers.Ayse, WorkspaceRole.Reader);
        var ayse = new IdentityUser(TestUsers.Ayse.Id, TestUsers.Ayse.UserName, "ayse@example.test");
        ayse.Name = TestUsers.Ayse.Name;
        ayse.Surname = TestUsers.Ayse.Surname;
        var identityUsers = GetRequiredService<IIdentityUserRepository>();
        identityUsers.GetCountAsync(Arg.Any<string?>(), cancellationToken: Arg.Any<CancellationToken>()).ReturnsForAnyArgs(1);
        identityUsers.GetListAsync(default, default, default, default, default, default, default, default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs([ayse]);

        var users = await PlatformUsers.GetListAsync(new PlatformUserListInput { Filter = "ayse" });

        users.TotalCount.ShouldBe(1);
        var user = users.Items.ShouldHaveSingleItem();
        user.FullName.ShouldBe($"{TestUsers.Ayse.Name} {TestUsers.Ayse.Surname}");
        user.Workspaces.Select(w => (w.WorkspaceId, w.Role)).ShouldBe(
            [(WorkspaceA, WorkspaceRole.TenantAdmin), (WorkspaceB, WorkspaceRole.Reader)], ignoreOrder: true);
    }

    private async Task RecordAsync(Guid workspaceId, TestUser actor, AuditAction action, int minutesAgo)
    {
        using (InWorkspace(workspaceId))
        {
            await WithUnitOfWorkAsync(() => GetRequiredService<IContractAuditEntryRepository>().InsertAsync(
                new ContractAuditEntry(Guid.NewGuid(), workspaceId, actor.Id, action, null, null, null, null, Clock.Now.AddMinutes(-minutesAgo))));
        }
    }
}
