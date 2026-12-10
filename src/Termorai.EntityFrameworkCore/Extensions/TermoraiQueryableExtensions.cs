using System.Linq;
using Termorai.Entities.Collections;
using Termorai.Entities.Documents;
using Termorai.Entities.Conversations;
using Termorai.Entities.Processing;
using Termorai.Entities.Reviews;
using Termorai.Models.Collections;
using Microsoft.EntityFrameworkCore;

namespace Termorai.Extensions;

/// <summary>Aggregate "details" = its child collections; one place defines what a full aggregate is.</summary>
public static class TermoraiQueryableExtensions
{
    public static IQueryable<Collection> IncludeDetails(this IQueryable<Collection> query, bool include = true)
    {
        return !include ? query : query.Include(c => c.Members);
    }

    public static IQueryable<DocumentProcessingRun> IncludeDetails(this IQueryable<DocumentProcessingRun> query, bool include = true)
    {
        return !include ? query : query.Include(r => r.Attempts);
    }

    public static IQueryable<ConversationMessage> IncludeDetails(this IQueryable<ConversationMessage> query, bool include = true)
    {
        return !include ? query : query.Include(m => m.Citations);
    }

    public static IQueryable<ReviewTask> IncludeDetails(this IQueryable<ReviewTask> query, bool include = true)
    {
        return !include ? query : query.Include(t => t.Comments).Include(t => t.StateChanges).AsSplitQuery();
    }

    /// <summary>Collections inside the access scope: the single place where the collection-level rule is applied.</summary>
    public static IQueryable<Collection> InScope(this IQueryable<Collection> query, CollectionAccessScope scope)
    {
        return scope.AllCollections ? query : query.Where(c => scope.CollectionIds.Contains(c.Id));
    }

    public static IQueryable<ContractDocument> InScope(this IQueryable<ContractDocument> query, CollectionAccessScope scope)
    {
        return scope.AllCollections ? query : query.Where(d => scope.CollectionIds.Contains(d.CollectionId));
    }
}
