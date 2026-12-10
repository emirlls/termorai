using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Workspaces;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Workspaces;

public interface IWorkspaceSettingsAppService : IApplicationService
{
    Task<WorkspaceSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceSettingsDto> UpdateAsync(WorkspaceSettingsUpdateDto input, CancellationToken cancellationToken = default);
}
