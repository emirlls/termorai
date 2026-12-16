using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;
using Termorai.Managers.Workspaces;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Workspaces;
using Termorai.Settings;
using Termorai.Workspaces;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Workspaces;

/// <summary>
/// Self-service entry for demos: a signed-in user without a workspace opens one for their company and becomes its
/// administrator. Allowed only while the platform setting is on and only for a user who is in no workspace yet;
/// otherwise workspaces are opened by invitation.
/// </summary>
[Authorize]
public class WorkspaceOnboardingAppService : TermoraiAppService, IWorkspaceOnboardingAppService
{
    private readonly IPlatformSettingStore _platformSettingStore;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly WorkspaceProvisioner _workspaceProvisioner;
    private readonly WorkspaceMembershipManager _workspaceMembershipManager;
    private readonly IWorkspacePermissionSynchronizer _workspacePermissionSynchronizer;
    private readonly WorkspaceMapper _workspaceMapper;

    public WorkspaceOnboardingAppService(
        IPlatformSettingStore platformSettingStore,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        WorkspaceProvisioner workspaceProvisioner,
        WorkspaceMembershipManager workspaceMembershipManager,
        IWorkspacePermissionSynchronizer workspacePermissionSynchronizer,
        WorkspaceMapper workspaceMapper
    )
    {
        _platformSettingStore = platformSettingStore;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _workspaceProvisioner = workspaceProvisioner;
        _workspaceMembershipManager = workspaceMembershipManager;
        _workspacePermissionSynchronizer = workspacePermissionSynchronizer;
        _workspaceMapper = workspaceMapper;
    }

    public async Task<WorkspaceOnboardingDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var canCreate = await _platformSettingStore.IsSelfServiceWorkspacesEnabledAsync()
                        && !await IsInAnyWorkspaceAsync(cancellationToken);
        return new WorkspaceOnboardingDto(canCreate);
    }

    public async Task<WorkspaceMembershipDto> CreateWorkspaceAsync(WorkspaceSelfServiceCreateDto input, CancellationToken cancellationToken = default)
    {
        if (!await _platformSettingStore.IsSelfServiceWorkspacesEnabledAsync())
        {
            throw new BusinessException(ExceptionCodes.Platform.SelfServiceDisabled);
        }

        if (await IsInAnyWorkspaceAsync(cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Platform.AlreadyInWorkspace);
        }

        var userId = CurrentUser.GetId();
        var tenant = await _workspaceProvisioner.CreateAsync(input.Name, cancellationToken);
        using (CurrentTenant.Change(tenant.Id))
        {
            var membership = await _workspaceMembershipManager.AddFounderAsync(tenant.Id, userId, cancellationToken);
            await _workspacePermissionSynchronizer.GrantRoleAsync(tenant.Id, userId, membership.Role);
            return _workspaceMapper.ToMembershipDto(membership, tenant.Name);
        }
    }

    private async Task<bool> IsInAnyWorkspaceAsync(CancellationToken cancellationToken)
    {
        var memberships = await _workspaceMembershipRepository.GetActiveListByUserIdAcrossTenantsAsync(CurrentUser.GetId(), cancellationToken);
        return memberships.Count > 0;
    }
}
