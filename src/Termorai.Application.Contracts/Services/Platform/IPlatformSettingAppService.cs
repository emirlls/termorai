using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Platform;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Platform;

public interface IPlatformSettingAppService : IApplicationService
{
    Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input, CancellationToken cancellationToken = default);
}
