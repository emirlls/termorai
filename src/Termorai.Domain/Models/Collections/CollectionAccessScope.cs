using System;
using System.Collections.Generic;
using System.Linq;

namespace Termorai.Models.Collections;

/// <summary>
/// The collections a user may read in the current workspace: every collection, or only the listed ones. Every query
/// that returns documents, chunks, fields, findings or citations is filtered by it before content leaves the server.
/// </summary>
public sealed class CollectionAccessScope
{
    private CollectionAccessScope(bool allCollections, IReadOnlyCollection<Guid> collectionIds)
    {
        AllCollections = allCollections;
        CollectionIds = collectionIds;
    }

    public bool AllCollections { get; }

    /// <summary>The accessible collections when <see cref="AllCollections"/> is false.</summary>
    public IReadOnlyCollection<Guid> CollectionIds { get; }

    public static CollectionAccessScope All { get; } = new(true, []);

    public static CollectionAccessScope Limited(IEnumerable<Guid> collectionIds) => new(false, collectionIds.Distinct().ToList());

    public bool Allows(Guid collectionId) => AllCollections || CollectionIds.Contains(collectionId);

    /// <summary>The requested collections that are inside the scope.</summary>
    public CollectionAccessScope Narrow(Guid collectionId) =>
        Allows(collectionId) ? Limited([collectionId]) : Limited([]);
}
