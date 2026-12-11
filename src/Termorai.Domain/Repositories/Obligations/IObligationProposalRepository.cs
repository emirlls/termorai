using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Obligations;

public interface IObligationProposalRepository : IRepository<ObligationProposal, Guid>
{
    Task<List<ObligationProposal>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Suggestions of non-archived documents in the scope, newest documents first; <paramref name="openOnly"/> keeps undecided ones.</summary>
    Task<List<ObligationProposal>> GetListInScopeAsync(
        CollectionAccessScope scope,
        ObligationProposalStatus? status,
        bool openOnly,
        Guid? documentId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        ObligationProposalStatus? status,
        bool openOnly,
        Guid? documentId,
        CancellationToken cancellationToken = default);

    Task<List<ObligationProposal>> GetListByObligationAsync(Guid obligationId, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
