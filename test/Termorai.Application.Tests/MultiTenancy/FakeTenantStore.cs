using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace Termorai.MultiTenancy;

/// <summary>Tenant records live in the host database, which these tests do not create: every tenant id is an active company.</summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ITenantStore))]
public class FakeTenantStore : ITenantStore, ISingletonDependency
{
    public Task<TenantConfiguration?> FindAsync(string normalizedName) => Task.FromResult<TenantConfiguration?>(null);

    public Task<TenantConfiguration?> FindAsync(Guid id) => Task.FromResult<TenantConfiguration?>(Create(id));

    public Task<IReadOnlyList<TenantConfiguration>> GetListAsync(bool includeDetails = false) =>
        Task.FromResult<IReadOnlyList<TenantConfiguration>>([]);

    public TenantConfiguration? Find(string normalizedName) => null;

    public TenantConfiguration? Find(Guid id) => Create(id);

    private static TenantConfiguration Create(Guid id) => new(id, id.ToString("N")) { IsActive = true };
}
