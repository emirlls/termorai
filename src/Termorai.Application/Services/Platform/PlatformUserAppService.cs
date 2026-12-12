using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Dtos.Platform;
using Termorai.Permissions.Platform;
using Termorai.Repositories.Workspaces;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Termorai.Services.Platform;

/// <summary>Every account of the platform and the workspaces it belongs to; host administrator only, read-only.</summary>
[Authorize(PlatformPermissions.Default)]
public class PlatformUserAppService : TermoraiAppService, IPlatformUserAppService
{
    private readonly IIdentityUserRepository _identityUserRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly ITenantStore _tenantStore;

    public PlatformUserAppService(
        IIdentityUserRepository identityUserRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        ITenantStore tenantStore
    )
    {
        _identityUserRepository = identityUserRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _tenantStore = tenantStore;
    }

    public async Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input, CancellationToken cancellationToken = default)
    {
        if (CurrentTenant.Id is not null)
        {
            throw new AbpAuthorizationException();
        }

        var filter = string.IsNullOrWhiteSpace(input.Filter) ? null : input.Filter.Trim();
        var totalCount = await _identityUserRepository.GetCountAsync(filter: filter, cancellationToken: cancellationToken);
        var users = await _identityUserRepository.GetListAsync(
            sorting: $"{nameof(IdentityUser.CreationTime)} DESC",
            maxResultCount: input.MaxResultCount,
            skipCount: input.SkipCount,
            filter: filter,
            cancellationToken: cancellationToken);

        var memberships = await _workspaceMembershipRepository.GetListByUserIdsAcrossTenantsAsync(
            users.Select(u => u.Id).ToList(), cancellationToken);
        var workspaceNames = await GetWorkspaceNamesAsync(memberships.Select(m => m.TenantId!.Value), cancellationToken);
        var byUser = memberships.ToLookup(m => m.UserId);
        var now = Clock.Now;

        return new PagedResultDto<PlatformUserDto>(totalCount, users.Select(u => new PlatformUserDto(
            u.Id,
            u.UserName,
            u.Email,
            FullName(u),
            u.EmailConfirmed,
            u.IsActive,
            u.LockoutEnabled && u.LockoutEnd > now,
            u.CreationTime,
            byUser[u.Id]
                .Select(m => new PlatformUserWorkspaceDto(m.TenantId!.Value, workspaceNames.GetValueOrDefault(m.TenantId.Value, string.Empty), m.Role, m.IsActive))
                .ToList())).ToList());
    }

    /// <summary>Names of the given workspaces through the cached tenant store; an unknown workspace keeps an empty name.</summary>
    private async Task<Dictionary<Guid, string>> GetWorkspaceNamesAsync(IEnumerable<Guid> tenantIds, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>();
        foreach (var tenantId in tenantIds.Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            names[tenantId] = (await _tenantStore.FindAsync(tenantId))?.Name ?? string.Empty;
        }

        return names;
    }

    private static string? FullName(IdentityUser user)
    {
        var name = string.Join(' ', new[] { user.Name, user.Surname }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return name.Length > 0 ? name : null;
    }
}
