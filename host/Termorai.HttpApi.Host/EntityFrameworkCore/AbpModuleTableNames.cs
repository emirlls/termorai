using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace Termorai.EntityFrameworkCore;

/// <summary>
/// Table names of the ABP modules used by the host: no "Abp" prefix, then snake-cased by the DbContext,
/// e.g. AbpPermissionGrants -> permission_grants, AbpUsers -> users, AbpTenants -> tenants.
/// OpenIddict keeps a prefix so its generic names stay recognizable: openiddict_applications, openiddict_tokens ...
/// </summary>
public static class AbpModuleTableNames
{
    private const string OpenIddictTablePrefix = "Openiddict";

    /// <summary>Must run before the first model is built, so it is called from the DbContext's static constructor.</summary>
    public static void Configure()
    {
        AbpCommonDbProperties.DbTablePrefix = string.Empty;
        AbpIdentityDbProperties.DbTablePrefix = string.Empty;
        AbpPermissionManagementDbProperties.DbTablePrefix = string.Empty;
        AbpSettingManagementDbProperties.DbTablePrefix = string.Empty;
        AbpTenantManagementDbProperties.DbTablePrefix = string.Empty;
        AbpOpenIddictDbProperties.DbTablePrefix = OpenIddictTablePrefix;
    }
}
