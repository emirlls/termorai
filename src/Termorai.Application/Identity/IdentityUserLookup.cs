using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Termorai.Identity;

public class IdentityUserLookup : IUserLookup, ITransientDependency
{
    private readonly IIdentityUserRepository _identityUserRepository;
    private readonly ICurrentTenant _currentTenant;

    public IdentityUserLookup(IIdentityUserRepository identityUserRepository, ICurrentTenant currentTenant)
    {
        _identityUserRepository = identityUserRepository;
        _currentTenant = currentTenant;
    }

    public async Task<Dictionary<Guid, UserSummary>> GetAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        using (_currentTenant.Change(null))
        {
            var users = await _identityUserRepository.GetListByIdsAsync(ids, cancellationToken: cancellationToken);
            return users.ToDictionary(u => u.Id, u => new UserSummary(u.Id, u.UserName, u.Email, FullName(u)));
        }
    }

    private static string? FullName(IdentityUser user)
    {
        var name = string.Join(' ', new[] { user.Name, user.Surname }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return name.Length > 0 ? name : null;
    }
}
