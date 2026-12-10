using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Workspaces;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Workspaces;

/// <summary>
/// The workspace a request acts in. The tenant chosen by the client only selects the context: access needs an active
/// membership of that workspace as well as the permission, so a removed member loses access at once.
/// </summary>
public class WorkspaceAccessManager : DomainService
{
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;

    public WorkspaceAccessManager(IWorkspaceMembershipRepository workspaceMembershipRepository)
    {
        _workspaceMembershipRepository = workspaceMembershipRepository;
    }

    /// <returns>The caller's active membership of the current workspace.</returns>
    public async Task<WorkspaceMembership> EnsureActiveMemberAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var membership = await _workspaceMembershipRepository.FindByUserIdAsync(userId, cancellationToken);
        if (membership is not { IsActive: true } || membership.TenantId != tenantId)
        {
            throw new BusinessException(ExceptionCodes.Workspace.MembershipRequired);
        }

        return membership;
    }
}
