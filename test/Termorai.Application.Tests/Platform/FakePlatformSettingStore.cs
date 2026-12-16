using System.Threading.Tasks;
using Termorai.Settings;
using Volo.Abp.DependencyInjection;

namespace Termorai.Platform;

/// <summary>The platform settings in memory; the settings table lives in the host database.</summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IPlatformSettingStore), typeof(FakePlatformSettingStore))]
public class FakePlatformSettingStore : IPlatformSettingStore, ISingletonDependency
{
    public bool SelfServiceWorkspaces { get; set; } = true;

    public Task<bool> IsSelfServiceWorkspacesEnabledAsync() => Task.FromResult(SelfServiceWorkspaces);

    public Task SetSelfServiceWorkspacesEnabledAsync(bool enabled)
    {
        SelfServiceWorkspaces = enabled;
        return Task.CompletedTask;
    }
}
