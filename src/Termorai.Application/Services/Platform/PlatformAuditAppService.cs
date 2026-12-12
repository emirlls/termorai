using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Dtos.Platform;
using Termorai.Identity;
using Termorai.Permissions.Platform;
using Termorai.Repositories.Audit;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;

namespace Termorai.Services.Platform;

/// <summary>The audit log of every workspace in one list; host administrator only, read-only.</summary>
[Authorize(PlatformPermissions.Default)]
public class PlatformAuditAppService : TermoraiAppService, IPlatformAuditAppService
{
    private readonly IContractAuditEntryRepository _contractAuditEntryRepository;
    private readonly ITenantStore _tenantStore;
    private readonly IUserLookup _userLookup;

    public PlatformAuditAppService(
        IContractAuditEntryRepository contractAuditEntryRepository,
        ITenantStore tenantStore,
        IUserLookup userLookup
    )
    {
        _contractAuditEntryRepository = contractAuditEntryRepository;
        _tenantStore = tenantStore;
        _userLookup = userLookup;
    }

    public async Task<PagedResultDto<PlatformAuditEntryDto>> GetListAsync(PlatformAuditEntryListInput input, CancellationToken cancellationToken = default)
    {
        if (CurrentTenant.Id is not null)
        {
            throw new AbpAuthorizationException();
        }

        var totalCount = await _contractAuditEntryRepository.GetFilteredCountAcrossTenantsAsync(
            input.WorkspaceId, input.Action, input.ActorUserId, input.From, input.To, cancellationToken);
        var entries = await _contractAuditEntryRepository.GetFilteredListAcrossTenantsAsync(
            input.WorkspaceId, input.Action, input.ActorUserId, input.From, input.To, input.SkipCount, input.MaxResultCount, cancellationToken);
        var users = await _userLookup.GetAsync(entries.Select(e => e.ActorUserId), cancellationToken);
        var workspaceNames = await GetWorkspaceNamesAsync(entries.Where(e => e.TenantId is not null).Select(e => e.TenantId!.Value), cancellationToken);

        return new PagedResultDto<PlatformAuditEntryDto>(totalCount, entries.Select(e =>
        {
            var actor = users.GetValueOrDefault(e.ActorUserId);
            return new PlatformAuditEntryDto(
                e.Id,
                e.TenantId,
                e.TenantId is { } tenantId ? workspaceNames.GetValueOrDefault(tenantId) : null,
                e.ActorUserId,
                actor?.FullName ?? actor?.UserName,
                actor?.Email,
                e.Action,
                e.DocumentId,
                e.TargetId,
                e.Details,
                e.OccurredAt);
        }).ToList());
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
}
