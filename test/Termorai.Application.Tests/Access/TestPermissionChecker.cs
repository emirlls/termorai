using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Termorai.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Termorai.Access;

/// <summary>
/// Workspace permissions come from the grants of <see cref="FakeWorkspacePermissionStore"/>; anything else (and a
/// user without recorded grants, for tests that do not care) is allowed.
/// </summary>
public class TestPermissionChecker : IPermissionChecker
{
    private readonly FakeWorkspacePermissionStore _store;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private readonly ICurrentTenant _currentTenant;

    public TestPermissionChecker(FakeWorkspacePermissionStore store, ICurrentPrincipalAccessor currentPrincipalAccessor, ICurrentTenant currentTenant)
    {
        _store = store;
        _currentPrincipalAccessor = currentPrincipalAccessor;
        _currentTenant = currentTenant;
    }

    public Task<bool> IsGrantedAsync(string name) => IsGrantedAsync(_currentPrincipalAccessor.Principal, name);

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name)
    {
        return Task.FromResult(IsGranted(claimsPrincipal, name));
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names) => IsGrantedAsync(_currentPrincipalAccessor.Principal, names);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = IsGranted(claimsPrincipal, name) ? PermissionGrantResult.Granted : PermissionGrantResult.Prohibited;
        }

        return Task.FromResult(result);
    }

    private bool IsGranted(ClaimsPrincipal? principal, string name)
    {
        if (!TermoraiPermissions.GetAllWorkspacePermissions().Contains(name))
        {
            return true;
        }

        var userId = principal?.FindFirst(AbpClaimTypes.UserId)?.Value;
        var tenantId = principal?.FindFirst(AbpClaimTypes.TenantId)?.Value is { } claim ? Guid.Parse(claim) : _currentTenant.Id;
        if (userId is null || tenantId is null)
        {
            return true;
        }

        return _store.Find(tenantId.Value, Guid.Parse(userId)) is not { } grants || grants.Contains(name);
    }
}
