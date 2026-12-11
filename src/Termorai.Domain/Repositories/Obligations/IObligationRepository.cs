using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Obligations;
using Termorai.Models.Obligations;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Obligations;

public interface IObligationRepository : IRepository<Obligation, Guid>
{
    Task<List<Obligation>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Visible obligations of non-archived documents, soonest due date first.</summary>
    Task<List<Obligation>> GetListInScopeAsync(
        ObligationVisibility visibility,
        ObligationFilter filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(ObligationVisibility visibility, ObligationFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Counts of the visible obligations by the department of their contract.</summary>
    Task<List<ObligationReportRow>> GetReportAsync(
        ObligationVisibility visibility,
        DateOnly today,
        DateOnly dueSoonUntil,
        CancellationToken cancellationToken = default);

    /// <summary>Open obligations of non-archived documents in the current workspace that may need a reminder or an overdue notice.</summary>
    Task<List<Obligation>> GetReminderCandidatesAsync(DateOnly today, int maxResultCount, CancellationToken cancellationToken = default);

    /// <summary>Analysed documents of the current workspace without any derived obligation, e.g. processed before obligations existed.</summary>
    Task<List<Guid>> GetDocumentIdsWithoutDerivedAsync(int maxResultCount, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Open obligations of the current workspace kept to business days, for moving them when holidays change.</summary>
    Task<List<Obligation>> GetOpenWithBusinessDayRuleAsync(CancellationToken cancellationToken = default);
}
