using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Obligations;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Termorai.Models.Obligations;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Obligations;

public class EfCoreObligationRepository : EfCoreRepository<ITermoraiDbContext, Obligation, Guid>, IObligationRepository
{
    public EfCoreObligationRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Obligation>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(o => o.DocumentId == documentId)
            .OrderBy(o => o.DueDate)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Obligation>> GetListInScopeAsync(
        ObligationVisibility visibility,
        ObligationFilter filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(visibility, filter))
            .OrderBy(o => o.DueDate)
            .ThenBy(o => o.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(ObligationVisibility visibility, ObligationFilter filter, CancellationToken cancellationToken = default)
    {
        return await (await FilterAsync(visibility, filter)).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ObligationReportRow>> GetReportAsync(
        ObligationVisibility visibility,
        DateOnly today,
        DateOnly dueSoonUntil,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync();
        var rows = await (from o in await FilterAsync(visibility, new ObligationFilter())
                          join d in dbContext.ContractDocuments on o.DocumentId equals d.Id
                          group o by d.DepartmentId into g
                          select new
                          {
                              DepartmentId = g.Key,
                              Open = g.Count(x => x.Status == ObligationStatus.Open),
                              Overdue = g.Count(x => x.Status == ObligationStatus.Open && x.DueDate < today),
                              DueSoon = g.Count(x => x.Status == ObligationStatus.Open && x.DueDate >= today && x.DueDate <= dueSoonUntil),
                              Completed = g.Count(x => x.Status == ObligationStatus.Completed)
                          })
            .ToListAsync(GetCancellationToken(cancellationToken));
        return rows.Select(r => new ObligationReportRow(r.DepartmentId, r.Open, r.Overdue, r.DueSoon, r.Completed)).ToList();
    }

    public async Task<List<Obligation>> GetReminderCandidatesAsync(DateOnly today, int maxResultCount, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var activeDocuments = dbContext.ContractDocuments.Where(d => d.Status != DocumentStatus.Archived).Select(d => d.Id);

        // Lead times are at most a year, so anything due later cannot need a reminder yet; the entity decides the rest.
        var horizon = today.AddDays(Constants.ObligationConstants.MaxReminderDays);
        return await (await GetQueryableAsync())
            .Where(o => o.Status == ObligationStatus.Open && activeDocuments.Contains(o.DocumentId))
            .Where(o => (o.DueDate >= today && o.DueDate <= horizon && o.RemindedForDueDate != o.DueDate)
                        || (o.DueDate < today && o.OverdueNotifiedForDueDate != o.DueDate))
            .OrderBy(o => o.DueDate)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetDocumentIdsWithoutDerivedAsync(int maxResultCount, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var derived = (await GetQueryableAsync()).Where(o => o.Source == ObligationSource.Derived).Select(o => o.DocumentId);
        return await dbContext.ContractDocuments
            .Where(d => (d.Status == DocumentStatus.Ready || d.Status == DocumentStatus.PartiallyReady) && d.CurrentVersionId != null)
            .Where(d => !derived.Contains(d.Id))
            .OrderBy(d => d.CreationTime)
            .Select(d => d.Id)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(o => o.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Obligation>> GetOpenWithBusinessDayRuleAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(o => o.Status == ObligationStatus.Open && o.BusinessDayRule != BusinessDayRule.None)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    /// <summary>Visible obligations (see <see cref="ObligationVisibility"/>) of non-archived documents, filtered.</summary>
    private async Task<IQueryable<Obligation>> FilterAsync(ObligationVisibility visibility, ObligationFilter filter)
    {
        var dbContext = await GetDbContextAsync();
        var active = dbContext.ContractDocuments
            .Where(d => d.Status != DocumentStatus.Archived)
            .Where(d => filter.DepartmentId == null || d.DepartmentId == filter.DepartmentId);
        var readable = active.InScope(visibility.Scope).Select(d => d.Id);
        var department = visibility.ManagedDepartmentId;
        var managed = active.Where(d => department != null && d.DepartmentId == department).Select(d => d.Id);
        var activeIds = active.Select(d => d.Id);
        var userId = visibility.UserId;

        return (await GetQueryableAsync())
            .Where(o => readable.Contains(o.DocumentId)
                        || managed.Contains(o.DocumentId)
                        || (o.Assignees.Any(a => a.UserId == userId) && activeIds.Contains(o.DocumentId)))
            .Where(o => filter.Status == null || o.Status == filter.Status)
            .Where(o => filter.AssigneeUserId == null || o.Assignees.Any(a => a.UserId == filter.AssigneeUserId))
            .Where(o => filter.DocumentId == null || o.DocumentId == filter.DocumentId)
            .Where(o => filter.DueFrom == null || o.DueDate >= filter.DueFrom)
            .Where(o => filter.DueTo == null || o.DueDate <= filter.DueTo)
            .Where(o => filter.OverdueBefore == null || (o.Status == ObligationStatus.Open && o.DueDate < filter.OverdueBefore))
            .Where(o => !filter.PendingChangeOnly || o.PendingChangeKind != null);
    }
}
