using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Dtos.Platform;
using Termorai.Permissions.Platform;
using Termorai.Settings;
using Volo.Abp.Authorization;

namespace Termorai.Services.Platform;

/// <summary>The platform-wide settings; host administrator only.</summary>
[Authorize(PlatformPermissions.Default)]
public class PlatformSettingAppService : TermoraiAppService, IPlatformSettingAppService
{
    private readonly IPlatformSettingStore _platformSettingStore;

    public PlatformSettingAppService(IPlatformSettingStore platformSettingStore)
    {
        _platformSettingStore = platformSettingStore;
    }

    public async Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        EnsureHost();
        return new PlatformSettingsDto(await _platformSettingStore.IsSelfServiceWorkspacesEnabledAsync());
    }

    [Authorize(PlatformPermissions.Manage)]
    public async Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input, CancellationToken cancellationToken = default)
    {
        EnsureHost();
        await _platformSettingStore.SetSelfServiceWorkspacesEnabledAsync(input.SelfServiceWorkspaces);
        return await GetAsync(cancellationToken);
    }

    private void EnsureHost()
    {
        if (CurrentTenant.Id is not null)
        {
            throw new AbpAuthorizationException();
        }
    }
}
