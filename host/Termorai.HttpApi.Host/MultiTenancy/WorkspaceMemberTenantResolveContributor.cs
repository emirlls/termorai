using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Termorai.Repositories.Workspaces;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Termorai.MultiTenancy;

/// <summary>
/// Replaces ABP's <see cref="CurrentUserTenantResolveContributor"/>. Users live in the host and join workspaces
/// (tenants) through memberships, so their tokens carry no tenant; the web client picks the workspace with the
/// <c>__tenant</c> header. ABP's contributor would pin every signed-in host user to the host and ignore that header.
/// This one accepts the header only for a workspace the user is an active member of; otherwise the request stays in
/// the host. A user that does belong to a tenant keeps that tenant, as before.
/// </summary>
public class WorkspaceMemberTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "WorkspaceMember";

    public override string Name => ContributorName;

    /// <summary>Puts this contributor in the place of ABP's <see cref="CurrentUserTenantResolveContributor"/>.</summary>
    public static void ReplaceCurrentUserContributor(AbpTenantResolveOptions options)
    {
        var index = options.TenantResolvers.FindIndex(r => r is CurrentUserTenantResolveContributor);
        if (index < 0)
        {
            throw new InvalidOperationException("ABP's current user tenant resolver was not found; the workspace resolver cannot replace it.");
        }

        options.TenantResolvers[index] = new WorkspaceMemberTenantResolveContributor();
    }

    public override async Task ResolveAsync(ITenantResolveContext context)
    {
        var currentUser = context.ServiceProvider.GetRequiredService<ICurrentUser>();
        if (!currentUser.IsAuthenticated)
        {
            return;
        }

        // A signed-in user's workspace is decided here alone; no later contributor may read the header unchecked.
        context.Handled = true;

        if (currentUser.TenantId.HasValue)
        {
            context.TenantIdOrName = currentUser.TenantId.Value.ToString();
            return;
        }

        var requested = GetRequestedTenantId(context.ServiceProvider);
        if (requested is null || currentUser.Id is null)
        {
            return;
        }

        var unitOfWorkManager = context.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        var membershipRepository = context.ServiceProvider.GetRequiredService<IWorkspaceMembershipRepository>();
        using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        var memberships = await membershipRepository.GetActiveListByUserIdAcrossTenantsAsync(currentUser.Id.Value);
        await uow.CompleteAsync();

        if (memberships.Any(m => m.TenantId == requested.Value))
        {
            context.TenantIdOrName = requested.Value.ToString();
        }
    }

    private static Guid? GetRequestedTenantId(IServiceProvider serviceProvider)
    {
        var httpContext = serviceProvider.GetService<IHttpContextAccessor>()?.HttpContext;
        if (httpContext is null)
        {
            return null;
        }

        var tenantKey = serviceProvider.GetRequiredService<IOptions<AbpAspNetCoreMultiTenancyOptions>>().Value.TenantKey;
        var value = httpContext.Request.Headers[tenantKey].FirstOrDefault();
        return Guid.TryParse(value, out var tenantId) ? tenantId : null;
    }
}
