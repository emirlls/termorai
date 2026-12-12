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
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Workspaces;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Workspaces;
using Termorai.Workspaces;
using Volo.Abp;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Users;

namespace Termorai.Services.Workspaces;

[Authorize]
public class WorkspaceInvitationAppService : TermoraiAppService, IWorkspaceInvitationAppService
{
    private readonly IWorkspaceInvitationRepository _workspaceInvitationRepository;
    private readonly WorkspaceInvitationManager _workspaceInvitationManager;
    private readonly WorkspaceMembershipManager _workspaceMembershipManager;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly IWorkspacePermissionSynchronizer _workspacePermissionSynchronizer;
    private readonly AuditManager _auditManager;
    private readonly ITenantRepository _tenantRepository;
    private readonly IIdentityUserRepository _identityUserRepository;
    private readonly WorkspaceMapper _workspaceMapper;
    private readonly IWorkspaceInvitationMailer _workspaceInvitationMailer;
    private readonly ITenantStore _tenantStore;

    public WorkspaceInvitationAppService(
        IWorkspaceInvitationRepository workspaceInvitationRepository,
        WorkspaceInvitationManager workspaceInvitationManager,
        WorkspaceMembershipManager workspaceMembershipManager,
        WorkspaceAccessManager workspaceAccessManager,
        IWorkspacePermissionSynchronizer workspacePermissionSynchronizer,
        AuditManager auditManager,
        ITenantRepository tenantRepository,
        IIdentityUserRepository identityUserRepository,
        WorkspaceMapper workspaceMapper,
        IWorkspaceInvitationMailer workspaceInvitationMailer,
        ITenantStore tenantStore
    )
    {
        _workspaceInvitationRepository = workspaceInvitationRepository;
        _workspaceInvitationManager = workspaceInvitationManager;
        _workspaceMembershipManager = workspaceMembershipManager;
        _workspaceAccessManager = workspaceAccessManager;
        _workspacePermissionSynchronizer = workspacePermissionSynchronizer;
        _auditManager = auditManager;
        _tenantRepository = tenantRepository;
        _identityUserRepository = identityUserRepository;
        _workspaceMapper = workspaceMapper;
        _workspaceInvitationMailer = workspaceInvitationMailer;
        _tenantStore = tenantStore;
    }

    [Authorize(WorkspacePermissions.Invite)]
    public async Task<WorkspaceInvitationDto> CreateAsync(WorkspaceInvitationCreateDto input, CancellationToken cancellationToken = default)
    {
        var membership = await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var created = await _workspaceInvitationManager.CreateAsync(
            membership.TenantId!.Value,
            input.Email,
            input.Role,
            input.ValidityHours ?? WorkspaceInvitationConstants.DefaultValidityHours,
            cancellationToken);

        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.MemberInvited, targetId: created.Invitation.Id,
            details: input.Role.ToString(), cancellationToken: cancellationToken);

        // The resolved workspace normally carries its name; the store is the fallback for a context set by id only.
        var workspaceName = CurrentTenant.Name ?? (await _tenantStore.FindAsync(membership.TenantId.Value))?.Name ?? string.Empty;
        var emailSent = await _workspaceInvitationMailer.SendAsync(
            new WorkspaceInvitationMail(input.Email.Trim(), workspaceName, created.Invitation.Role, created.Token,
                created.Invitation.ExpiresAt),
            cancellationToken);
        return _workspaceMapper.ToDto(created.Invitation, created.Token, emailSent);
    }

    [Authorize(WorkspacePermissions.Invite)]
    public async Task<List<WorkspaceInvitationDto>> GetPendingListAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var invitations = await _workspaceInvitationRepository.GetPendingListAsync(Clock.Now, cancellationToken);
        return invitations.Select(i => _workspaceMapper.ToDto(i)).ToList();
    }

    /// <summary>Open to every signed-in user: the token, the invited e-mail and a confirmed address are the proof.</summary>
    public async Task<WorkspaceMembershipDto> AcceptAsync(WorkspaceInvitationAcceptDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var verifiedEmail = await GetVerifiedEmailAsync(userId, cancellationToken);
        var invitation = await _workspaceInvitationManager.GetByTokenAsync(input.Token, cancellationToken);
        var tenantId = invitation.TenantId!.Value;

        Tenant? tenant;
        using (CurrentTenant.Change(null))
        {
            // A deleted workspace keeps its invitations in the database; they must not bring members back.
            tenant = await _tenantRepository.FindAsync(tenantId, includeDetails: false, cancellationToken)
                     ?? throw new BusinessException(ExceptionCodes.WorkspaceInvitation.TenantNotFound);
        }

        using (CurrentTenant.Change(tenantId))
        {
            var membership = await _workspaceMembershipManager.JoinAsync(invitation, userId, verifiedEmail, cancellationToken);
            await _workspacePermissionSynchronizer.GrantRoleAsync(tenantId, userId, membership.Role);
            return _workspaceMapper.ToMembershipDto(membership, tenant.Name);
        }
    }

    [Authorize(WorkspacePermissions.Invite)]
    public async Task RevokeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var invitation = await _workspaceInvitationRepository.FindAsync(id, cancellationToken: cancellationToken)
                         ?? throw new BusinessException(ExceptionCodes.WorkspaceInvitation.NotFound);
        invitation.Revoke();
        await _workspaceInvitationRepository.UpdateAsync(invitation, autoSave: true, cancellationToken);
    }

    /// <summary>Users are global (host side); an invitation can only be accepted with a confirmed e-mail address.</summary>
    private async Task<string> GetVerifiedEmailAsync(Guid userId, CancellationToken cancellationToken)
    {
        using (CurrentTenant.Change(null))
        {
            var user = await _identityUserRepository.FindAsync(userId, includeDetails: false, cancellationToken);
            if (user is null || !user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
            {
                throw new BusinessException(ExceptionCodes.WorkspaceInvitation.VerifiedUserEmailRequired);
            }

            return user.Email;
        }
    }
}
