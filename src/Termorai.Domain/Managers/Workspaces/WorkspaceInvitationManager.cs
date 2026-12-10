using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Models.Workspaces;
using Termorai.Repositories.Workspaces;
using Termorai.Security;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Workspaces;

public class WorkspaceInvitationManager : DomainService
{
    private readonly IWorkspaceInvitationRepository _workspaceInvitationRepository;
    private readonly IWorkspaceInvitationTokenGenerator _workspaceInvitationTokenGenerator;

    public WorkspaceInvitationManager(
        IWorkspaceInvitationRepository workspaceInvitationRepository,
        IWorkspaceInvitationTokenGenerator workspaceInvitationTokenGenerator
    )
    {
        _workspaceInvitationRepository = workspaceInvitationRepository;
        _workspaceInvitationTokenGenerator = workspaceInvitationTokenGenerator;
    }

    public async Task<CreatedWorkspaceInvitation> CreateAsync(
        Guid tenantId,
        string email,
        WorkspaceRole role,
        int validityHours,
        CancellationToken cancellationToken = default
    )
    {
        if (validityHours is < WorkspaceInvitationConstants.MinValidityHours or > WorkspaceInvitationConstants.MaxValidityHours)
        {
            throw new BusinessException(ExceptionCodes.WorkspaceInvitation.InvalidExpiry);
        }

        var now = Clock.Now;
        var token = _workspaceInvitationTokenGenerator.Generate();
        var invitation = new WorkspaceInvitation(
            GuidGenerator.Create(), tenantId, email, token.Hash, role, now.AddHours(validityHours), now);

        await _workspaceInvitationRepository.InsertAsync(invitation, autoSave: true, cancellationToken);
        return new CreatedWorkspaceInvitation(invitation, token.Value);
    }

    public async Task<WorkspaceInvitation> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var tokenHash = _workspaceInvitationTokenGenerator.Hash(token);
        var invitation = await _workspaceInvitationRepository.FindByTokenHashAcrossTenantsAsync(tokenHash, cancellationToken);
        return invitation?.TenantId is null
            ? throw new BusinessException(ExceptionCodes.WorkspaceInvitation.NotFound)
            : invitation;
    }
}
