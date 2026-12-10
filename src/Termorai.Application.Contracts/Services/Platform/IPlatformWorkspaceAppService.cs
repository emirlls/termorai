using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Platform;

public interface IPlatformWorkspaceAppService : IApplicationService
{
    Task<PagedResultDto<PlatformWorkspaceDto>> GetListAsync(PlatformWorkspaceListInput input, CancellationToken cancellationToken = default);

    Task<PlatformWorkspaceCreatedDto> CreateAsync(PlatformWorkspaceCreateDto input, CancellationToken cancellationToken = default);
}
