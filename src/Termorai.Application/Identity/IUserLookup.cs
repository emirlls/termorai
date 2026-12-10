using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Termorai.Identity;

/// <summary>Names of users for workspace pages. Users are global (host side), so they are read outside the tenant.</summary>
public interface IUserLookup
{
    Task<Dictionary<Guid, UserSummary>> GetAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
}
