using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Workspaces;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Workspaces;

/// <summary>How a signed-in user without a workspace gets into one without an invitation, when the platform allows it.</summary>
public interface IWorkspaceOnboardingAppService : IApplicationService
{
    Task<WorkspaceOnboardingDto> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates the user's company workspace and makes them its administrator.</summary>
    Task<WorkspaceMembershipDto> CreateWorkspaceAsync(WorkspaceSelfServiceCreateDto input, CancellationToken cancellationToken = default);
}
