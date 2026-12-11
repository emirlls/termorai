using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Dashboard;
using Termorai.Dtos.Obligations;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Models.Obligations;
using Termorai.Permissions.Obligations;
using Termorai.Profiles.Obligations;
using Termorai.Permissions.Workspaces;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Risks;
using Volo.Abp.Users;

namespace Termorai.Services.Dashboard;

/// <summary>Counts over the documents the user may read; nothing outside their scope is counted.</summary>
[Authorize(WorkspacePermissions.Default)]
public class DashboardAppService : TermoraiAppService, IDashboardAppService
{
    private static readonly DocumentStatus[] IndexedStatuses = [DocumentStatus.Analyzing, DocumentStatus.Ready, DocumentStatus.PartiallyReady];

    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IRiskFindingRepository _riskFindingRepository;
    private readonly IReviewTaskRepository _reviewTaskRepository;
    private readonly IObligationRepository _obligationRepository;
    private readonly ObligationMapper _obligationMapper;
    private readonly ObligationAccessResolver _obligationAccessResolver;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly IObligationProposalRepository _proposalRepository;

    public DashboardAppService(
        IContractDocumentRepository contractDocumentRepository,
        IExtractedFieldRepository extractedFieldRepository,
        IRiskFindingRepository riskFindingRepository,
        IReviewTaskRepository reviewTaskRepository,
        IObligationRepository obligationRepository,
        ObligationMapper obligationMapper,
        ObligationAccessResolver obligationAccessResolver,
        CollectionAccessResolver collectionAccessResolver,
        IObligationProposalRepository proposalRepository
    )
    {
        _contractDocumentRepository = contractDocumentRepository;
        _extractedFieldRepository = extractedFieldRepository;
        _riskFindingRepository = riskFindingRepository;
        _reviewTaskRepository = reviewTaskRepository;
        _obligationRepository = obligationRepository;
        _obligationMapper = obligationMapper;
        _obligationAccessResolver = obligationAccessResolver;
        _collectionAccessResolver = collectionAccessResolver;
        _proposalRepository = proposalRepository;
    }

    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        var byStatus = await _contractDocumentRepository.GetStatusCountsInScopeAsync(scope, cancellationToken);
        var openFindings = await _riskFindingRepository.GetOpenCountsBySeverityInScopeAsync(scope, cancellationToken);
        var myTasks = await _reviewTaskRepository.GetCountInScopeAsync(scope, null, userId, null, cancellationToken)
                      - await _reviewTaskRepository.GetCountInScopeAsync(scope, ReviewTaskStatus.Approved, userId, null, cancellationToken)
                      - await _reviewTaskRepository.GetCountInScopeAsync(scope, ReviewTaskStatus.Rejected, userId, null, cancellationToken);
        var today = DateOnly.FromDateTime(Clock.Now);
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(userId, cancellationToken);
        var overdue = await _obligationRepository.GetCountInScopeAsync(visibility, new ObligationFilter(OverdueBefore: today), cancellationToken);
        // Only reviewers of suggestions see how many wait; for others the count would be a door they cannot open.
        var suggestions = await _collectionAccessResolver.IsGrantedAsync(userId, ObligationPermissions.Review)
            ? await _proposalRepository.GetCountInScopeAsync(scope, null, openOnly: true, null, cancellationToken)
            : 0;
        // Only those who may accept a change see how many wait.
        var changes = await _collectionAccessResolver.IsGrantedAsync(userId, ObligationPermissions.Manage)
            ? await _obligationRepository.GetCountInScopeAsync(visibility, new ObligationFilter(PendingChangeOnly: true), cancellationToken)
            : 0;

        return new DashboardDto(
            byStatus.Where(s => s.Key != DocumentStatus.Archived).Sum(s => s.Value),
            byStatus,
            openFindings,
            await GetUpcomingAsync(scope, cancellationToken),
            myTasks,
            overdue,
            await GetUpcomingObligationsAsync(visibility, today, cancellationToken),
            suggestions,
            changes);
    }

    /// <summary>Open obligations due from today to <see cref="ObligationConstants.UpcomingDays"/> days ahead, soonest first.</summary>
    private async Task<List<ObligationDto>> GetUpcomingObligationsAsync(
        ObligationVisibility visibility,
        DateOnly today,
        CancellationToken cancellationToken
    )
    {
        var filter = new ObligationFilter(ObligationStatus.Open, DueFrom: today, DueTo: today.AddDays(ObligationConstants.UpcomingDays));
        var obligations = await _obligationRepository.GetListInScopeAsync(visibility, filter, 0, ObligationConstants.UpcomingListSize, cancellationToken);
        var ids = obligations.Select(o => o.DocumentId).Distinct().ToList();
        var documents = (await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken))
            .ToDictionary(d => d.Id);
        return obligations
            .Select(o => _obligationMapper.ToDto(o, documents.GetValueOrDefault(o.DocumentId)?.Title, documents.GetValueOrDefault(o.DocumentId)?.DepartmentId, today))
            .ToList();
    }

    /// <summary>End dates within the window, from the current versions; human-verified values are marked as such.</summary>
    private async Task<List<UpcomingContractDto>> GetUpcomingAsync(Models.Collections.CollectionAccessScope scope, CancellationToken cancellationToken)
    {
        var documents = await _contractDocumentRepository.GetSearchableInScopeAsync(scope, IndexedStatuses, null, cancellationToken);
        var byVersion = documents.Where(d => d.CurrentVersionId is not null).ToDictionary(d => d.CurrentVersionId!.Value);
        if (byVersion.Count == 0)
        {
            return [];
        }

        var today = DateOnly.FromDateTime(Clock.Now);
        var fields = await _extractedFieldRepository.GetListByVersionsAsync(byVersion.Keys.ToList(), ContractFieldCatalog.Keys.EndDate, cancellationToken);
        return fields
            .Select(f => (field: f, date: DateOnly.TryParseExact(f.EffectiveValue, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d : (DateOnly?)null))
            .Where(x => x.date is { } d && d >= today && d.DayNumber - today.DayNumber <= DashboardConstants.UpcomingDays)
            .OrderBy(x => x.date)
            .Take(DashboardConstants.UpcomingListSize)
            .Select(x =>
            {
                var document = byVersion[x.field.DocumentVersionId];
                return new UpcomingContractDto(
                    document.Id, document.Title, document.CollectionId, x.field.FieldKey, x.date!.Value, x.date.Value.DayNumber - today.DayNumber,
                    x.field.ReviewStatus is FieldReviewStatus.Confirmed or FieldReviewStatus.Corrected);
            })
            .ToList();
    }
}
