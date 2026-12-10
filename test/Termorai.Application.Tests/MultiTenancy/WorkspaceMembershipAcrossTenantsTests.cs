using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Termorai.Enums;
using Termorai.Repositories.Workspaces;
using Termorai.Security;
using Xunit;

namespace Termorai.MultiTenancy;

/// <summary>The workspace resolver trusts this query to list exactly the workspaces a user may enter.</summary>
public class WorkspaceMembershipAcrossTenantsTests : TermoraiApplicationTestBase
{
    [Fact]
    public async Task Only_the_users_own_active_memberships_are_listed_across_workspaces()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.Reader);
        await JoinAsync(WorkspaceB, TestUsers.Ayse, WorkspaceRole.Reader);
        await JoinAsync(WorkspaceB, TestUsers.Mehmet, WorkspaceRole.TenantAdmin);
        await DeactivateAsync(WorkspaceB, TestUsers.Ayse);

        var ayse = await ListAsync(TestUsers.Ayse);
        var mehmet = await ListAsync(TestUsers.Mehmet);
        var zeynep = await ListAsync(TestUsers.Zeynep);

        ayse.ShouldBe([WorkspaceA]);
        mehmet.ShouldBe([WorkspaceB]);
        zeynep.ShouldBeEmpty();
    }

    private Task<System.Guid?[]> ListAsync(TestUser user) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IWorkspaceMembershipRepository>().GetActiveListByUserIdAcrossTenantsAsync(user.Id))
        .Select(m => m.TenantId).ToArray());

    private async Task DeactivateAsync(System.Guid tenantId, TestUser user)
    {
        using (InWorkspace(tenantId))
        {
            await WithUnitOfWorkAsync(async () =>
            {
                var repository = GetRequiredService<IWorkspaceMembershipRepository>();
                var membership = await repository.FindByUserIdAsync(user.Id) ?? throw new System.InvalidOperationException("no membership");
                membership.Deactivate();
                await repository.UpdateAsync(membership);
                return true;
            });
        }
    }
}
