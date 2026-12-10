using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Collections;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Collections;

public interface ICollectionRepository : IRepository<Collection, Guid>
{
    /// <summary>The collection when it is inside the scope; <c>null</c> otherwise, so a foreign id looks like a missing one.</summary>
    Task<Collection?> FindInScopeAsync(Guid id, CollectionAccessScope scope, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<List<Collection>> GetListInScopeAsync(
        CollectionAccessScope scope,
        bool includeArchived,
        string? filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(CollectionAccessScope scope, bool includeArchived, string? filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ids of the collections a collection-limited user may read in the current workspace: those the user was added
    /// to and those visible to all members.
    /// </summary>
    Task<List<Guid>> GetReadableIdsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(string name, Guid? excludedId, CancellationToken cancellationToken = default);
}
