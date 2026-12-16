using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;

namespace Termorai.Settings;

/// <summary>The platform settings as ABP global setting values (the settings table), falling back to their defaults.</summary>
public class PlatformSettingStore : IPlatformSettingStore, ITransientDependency
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public PlatformSettingStore(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public Task<bool> IsSelfServiceWorkspacesEnabledAsync() => _settingProvider.IsTrueAsync(PlatformSettingNames.SelfServiceWorkspaces);

    public Task SetSelfServiceWorkspacesEnabledAsync(bool enabled) =>
        _settingManager.SetGlobalAsync(PlatformSettingNames.SelfServiceWorkspaces, enabled.ToString().ToLowerInvariant());
}
