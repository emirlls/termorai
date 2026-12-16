using System.Threading.Tasks;

namespace Termorai.Settings;

/// <summary>
/// Reads and writes the platform-wide settings. Implemented by the host on ABP's setting management (global
/// values), which this layer does not reference.
/// </summary>
public interface IPlatformSettingStore
{
    Task<bool> IsSelfServiceWorkspacesEnabledAsync();

    Task SetSelfServiceWorkspacesEnabledAsync(bool enabled);
}
