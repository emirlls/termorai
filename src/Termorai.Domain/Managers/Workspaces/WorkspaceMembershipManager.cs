using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Workspaces;

/// <summary>Membership rules of the current workspace tenant. Call inside the tenant's scope.</summary>
public class WorkspaceMembershipManager : DomainService
{
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly IWorkspaceInvitationRepository _workspaceInvitationRepository;

    public WorkspaceMembershipManager(
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        IWorkspaceInvitationRepository workspaceInvitationRepository
    )
    {
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _workspaceInvitationRepository = workspaceInvitationRepository;
    }

    /// <summary>Accepts the invitation and creates or reactivates the user's membership with the invited role.</summary>
    public async Task<WorkspaceMembership> JoinAsync(
        WorkspaceInvitation invitation,
        Guid userId,
        string verifiedEmail,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = invitation.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var now = Clock.Now;
        invitation.Accept(userId, verifiedEmail, now);

        var membership = await _workspaceMembershipRepository.FindByUserIdAsync(userId, cancellationToken);
        if (membership is null)
        {
            membership = new WorkspaceMembership(GuidGenerator.Create(), tenantId, userId, invitation.Role, now);
            await _workspaceMembershipRepository.InsertAsync(membership, cancellationToken: cancellationToken);
        }
        else
        {
            membership.Reactivate(invitation.Role);
            await _workspaceMembershipRepository.UpdateAsync(membership, cancellationToken: cancellationToken);
        }

        await _workspaceInvitationRepository.UpdateAsync(invitation, autoSave: true, cancellationToken);
        return membership;
    }

    /// <summary>Makes the user the first administrator of a workspace that was just created for them.</summary>
    public async Task<WorkspaceMembership> AddFounderAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        var membership = new WorkspaceMembership(GuidGenerator.Create(), tenantId, userId, WorkspaceRole.TenantAdmin, Clock.Now);
        return await _workspaceMembershipRepository.InsertAsync(membership, autoSave: true, cancellationToken);
    }

    /// <summary>Changes a member's role; the last active administrator cannot give up the role.</summary>
    public async Task<WorkspaceMembership> ChangeRoleAsync(
        WorkspaceMembership membership,
        WorkspaceRole role,
        CancellationToken cancellationToken = default
    )
    {
        if (membership.Role == WorkspaceRole.TenantAdmin && role != WorkspaceRole.TenantAdmin)
        {
            await EnsureNotLastAdminAsync(membership, cancellationToken);
        }

        membership.ChangeRole(role);
        return await _workspaceMembershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
    }

    /// <summary>Removes a member's access; the last active administrator cannot be removed.</summary>
    public async Task<WorkspaceMembership> DeactivateAsync(WorkspaceMembership membership, CancellationToken cancellationToken = default)
    {
        if (membership is { IsActive: true, Role: WorkspaceRole.TenantAdmin })
        {
            await EnsureNotLastAdminAsync(membership, cancellationToken);
        }

        membership.Deactivate();
        return await _workspaceMembershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
    }

    private async Task EnsureNotLastAdminAsync(WorkspaceMembership membership, CancellationToken cancellationToken)
    {
        var adminCount = await _workspaceMembershipRepository.GetActiveAdminCountAsync(membership.TenantId!.Value, cancellationToken);
        if (adminCount <= 1)
        {
            throw new BusinessException(ExceptionCodes.Workspace.LastAdmin);
        }
    }
}
