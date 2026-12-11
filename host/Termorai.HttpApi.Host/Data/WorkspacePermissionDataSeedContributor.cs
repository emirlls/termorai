using System.Threading.Tasks;
using Termorai.Access;
using Termorai.Repositories.Workspaces;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Termorai.Data;

/// <summary>
/// Grants every active member the current permission preset of their workspace role, so permissions added in a
/// release (e.g. obligations) reach existing members too. Re-running is safe: grants are set, not added twice.
/// </summary>
public class WorkspacePermissionDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly IWorkspacePermissionSynchronizer _workspacePermissionSynchronizer;
    private readonly ICurrentTenant _currentTenant;

    public WorkspacePermissionDataSeedContributor(
        ITenantRepository tenantRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        IWorkspacePermissionSynchronizer workspacePermissionSynchronizer,
        ICurrentTenant currentTenant
    )
    {
        _tenantRepository = tenantRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _workspacePermissionSynchronizer = workspacePermissionSynchronizer;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        foreach (var tenant in await _tenantRepository.GetListAsync())
        {
            using (_currentTenant.Change(tenant.Id))
            {
                foreach (var membership in await _workspaceMembershipRepository.GetMemberListAsync(includeInactive: false))
                {
                    await _workspacePermissionSynchronizer.GrantRoleAsync(tenant.Id, membership.UserId, membership.Role);
                }
            }
        }
    }
}
