using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Platform;

public interface IPlatformUserAppService : IApplicationService
{
    Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input, CancellationToken cancellationToken = default);
}
