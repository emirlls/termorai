using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Constants;
using Termorai.Dtos.Platform;
using Termorai.Enums;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Platform;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Workspaces;
using Termorai.Workspaces;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.TenantManagement;

namespace Termorai.Services.Platform;

/// <summary>Host administration of workspaces: a workspace is a tenant created here with its first administrator invited.</summary>
[Authorize(PlatformPermissions.Default)]
public class PlatformWorkspaceAppService : TermoraiAppService, IPlatformWorkspaceAppService
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly WorkspaceInvitationManager _workspaceInvitationManager;
    private readonly WorkspaceProvisioner _workspaceProvisioner;
    private readonly WorkspaceMapper _workspaceMapper;
    private readonly IWorkspaceInvitationMailer _workspaceInvitationMailer;

    public PlatformWorkspaceAppService(
        ITenantRepository tenantRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        WorkspaceInvitationManager workspaceInvitationManager,
        WorkspaceProvisioner workspaceProvisioner,
        WorkspaceMapper workspaceMapper,
        IWorkspaceInvitationMailer workspaceInvitationMailer
    )
    {
        _tenantRepository = tenantRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _workspaceInvitationManager = workspaceInvitationManager;
        _workspaceProvisioner = workspaceProvisioner;
        _workspaceMapper = workspaceMapper;
        _workspaceInvitationMailer = workspaceInvitationMailer;
    }

    public async Task<PagedResultDto<PlatformWorkspaceDto>> GetListAsync(PlatformWorkspaceListInput input, CancellationToken cancellationToken = default)
    {
        EnsureHost();
        var totalCount = await _tenantRepository.GetCountAsync(input.Filter, cancellationToken);
        var tenants = await _tenantRepository.GetListAsync(
            nameof(Tenant.Name), input.MaxResultCount, input.SkipCount, input.Filter, includeDetails: false, cancellationToken);
        var counts = await _workspaceMembershipRepository.GetActiveCountsByTenantAcrossTenantsAsync(tenants.Select(t => t.Id).ToList(), cancellationToken);
        return new PagedResultDto<PlatformWorkspaceDto>(
            totalCount,
            tenants.Select(t => new PlatformWorkspaceDto(t.Id, t.Name, t.CreationTime, counts.GetValueOrDefault(t.Id))).ToList());
    }

    [Authorize(PlatformPermissions.Manage)]
    public async Task<PlatformWorkspaceCreatedDto> CreateAsync(PlatformWorkspaceCreateDto input, CancellationToken cancellationToken = default)
    {
        EnsureHost();
        var tenant = await _workspaceProvisioner.CreateAsync(input.Name, cancellationToken);

        using (CurrentTenant.Change(tenant.Id))
        {
            var created = await _workspaceInvitationManager.CreateAsync(
                tenant.Id,
                input.AdminEmail,
                WorkspaceRole.TenantAdmin,
                input.ValidityHours ?? WorkspaceInvitationConstants.DefaultValidityHours,
                cancellationToken);

            var emailSent = await _workspaceInvitationMailer.SendAsync(
                new WorkspaceInvitationMail(input.AdminEmail.Trim(), tenant.Name, created.Invitation.Role, created.Token,
                    created.Invitation.ExpiresAt),
                cancellationToken);

            return new PlatformWorkspaceCreatedDto(
                new PlatformWorkspaceDto(tenant.Id, tenant.Name, tenant.CreationTime, 0),
                _workspaceMapper.ToDto(created.Invitation, created.Token, emailSent));
        }
    }

    private void EnsureHost()
    {
        if (CurrentTenant.Id is not null)
        {
            throw new AbpAuthorizationException();
        }
    }
}
