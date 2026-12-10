using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Security;
using Volo.Abp.DependencyInjection;

namespace Termorai.Identity;

/// <summary>The identity tables live in the host database, which these tests do not create.</summary>
public class FakeUserLookup : IUserLookup, ISingletonDependency
{
    private static readonly TestUser[] Users = [TestUsers.Ayse, TestUsers.Mehmet, TestUsers.Zeynep];

    public Task<Dictionary<Guid, UserSummary>> GetAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult(Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionary(u => u.Id, u => new UserSummary(u.Id, u.UserName, $"{u.UserName}@example.test", $"{u.Name} {u.Surname}")));
    }
}
