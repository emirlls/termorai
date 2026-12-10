using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Enums;
using Termorai.Models.Collections;
using Termorai.Models.Documents;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Documents;

public interface IContractDocumentRepository : IRepository<ContractDocument, Guid>
{
    /// <summary>The document when its collection is inside the scope; <c>null</c> otherwise, so a foreign id looks missing.</summary>
    Task<ContractDocument?> FindInScopeAsync(Guid id, CollectionAccessScope scope, CancellationToken cancellationToken = default);

    Task<List<ContractDocument>> GetListInScopeAsync(
        CollectionAccessScope scope,
        DocumentListFilter filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(CollectionAccessScope scope, DocumentListFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Ids of the given documents that are inside the scope and not archived.</summary>
    Task<List<Guid>> GetIdsInScopeAsync(CollectionAccessScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Documents inside the scope in one of the given statuses, optionally only one document.</summary>
    Task<List<ContractDocument>> GetSearchableInScopeAsync(
        CollectionAccessScope scope,
        IReadOnlyCollection<DocumentStatus> statuses,
        Guid? documentId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<DocumentStatus, int>> GetStatusCountsInScopeAsync(CollectionAccessScope scope, CancellationToken cancellationToken = default);

    /// <summary>Archived documents of the current workspace archived before the given time (retention).</summary>
    Task<List<ContractDocument>> GetArchivedBeforeAsync(DateTime archivedBefore, int maxResultCount, CancellationToken cancellationToken = default);
}
