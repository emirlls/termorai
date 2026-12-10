using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;
using Termorai.Enums;
using Termorai.Identity;
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Workspaces;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Users;
using Volo.Abp.TenantManagement;

namespace Termorai.Services.Workspaces;

[Authorize]
public class WorkspaceMembershipAppService : TermoraiAppService, IWorkspaceMembershipAppService
{
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly WorkspaceMembershipManager _workspaceMembershipManager;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly IWorkspacePermissionSynchronizer _workspacePermissionSynchronizer;
    private readonly AuditManager _auditManager;
    private readonly ITenantRepository _tenantRepository;
    private readonly IUserLookup _userLookup;
    private readonly WorkspaceMapper _workspaceMapper;

    public WorkspaceMembershipAppService(
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        WorkspaceMembershipManager workspaceMembershipManager,
        WorkspaceAccessManager workspaceAccessManager,
        IWorkspacePermissionSynchronizer workspacePermissionSynchronizer,
        AuditManager auditManager,
        ITenantRepository tenantRepository,
        IUserLookup userLookup,
        WorkspaceMapper workspaceMapper
    )
    {
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _workspaceMembershipManager = workspaceMembershipManager;
        _workspaceAccessManager = workspaceAccessManager;
        _workspacePermissionSynchronizer = workspacePermissionSynchronizer;
        _auditManager = auditManager;
        _tenantRepository = tenantRepository;
        _userLookup = userLookup;
        _workspaceMapper = workspaceMapper;
    }

    [Authorize(WorkspacePermissions.Default)]
    public async Task<List<WorkspaceMembershipDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var memberships = await _workspaceMembershipRepository.GetActiveListByUserIdAcrossTenantsAsync(CurrentUser.GetId(), cancellationToken);
        var names = new Dictionary<Guid, string>();
        using (CurrentTenant.Change(null))
        {
            foreach (var tenantId in memberships.Select(m => m.TenantId!.Value).Distinct())
            {
                if (await _tenantRepository.FindAsync(tenantId, includeDetails: false, cancellationToken) is { } tenant)
                {
                    names[tenantId] = tenant.Name;
                }
            }
        }

        // A deleted workspace keeps its rows; it is not offered any more.
        return memberships
            .Where(m => names.ContainsKey(m.TenantId!.Value))
            .Select(m => _workspaceMapper.ToMembershipDto(m, names[m.TenantId!.Value]))
            .ToList();
    }

    [Authorize(WorkspacePermissions.Default)]
    public async Task<List<WorkspaceMemberDto>> GetMembersAsync(WorkspaceMemberListInput input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var members = await _workspaceMembershipRepository.GetMemberListAsync(input.IncludeInactive, cancellationToken);
        var users = await _userLookup.GetAsync(members.Select(m => m.UserId), cancellationToken);
        return members.Select(m => _workspaceMapper.ToMemberDto(m, users.GetValueOrDefault(m.UserId))).ToList();
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceMemberDto> ChangeRoleAsync(Guid id, WorkspaceMemberRoleUpdateDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var membership = await GetMembershipAsync(id, cancellationToken);
        membership = await _workspaceMembershipManager.ChangeRoleAsync(membership, input.Role, cancellationToken);
        if (membership.IsActive)
        {
            await _workspacePermissionSynchronizer.GrantRoleAsync(membership.TenantId!.Value, membership.UserId, membership.Role);
        }

        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.MemberRoleChanged, targetId: membership.UserId,
            details: input.Role.ToString(), cancellationToken: cancellationToken);
        var users = await _userLookup.GetAsync([membership.UserId], cancellationToken);
        return _workspaceMapper.ToMemberDto(membership, users.GetValueOrDefault(membership.UserId));
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var membership = await GetMembershipAsync(id, cancellationToken);
        await _workspaceMembershipManager.DeactivateAsync(membership, cancellationToken);
        await _workspacePermissionSynchronizer.RevokeAllAsync(membership.TenantId!.Value, membership.UserId);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.MemberDeactivated, targetId: membership.UserId,
            cancellationToken: cancellationToken);
    }

    private async Task<Entities.Workspaces.WorkspaceMembership> GetMembershipAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _workspaceMembershipRepository.FindAsync(id, cancellationToken: cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
    }
}
