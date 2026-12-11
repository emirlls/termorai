using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Calendars;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Extraction;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Obligations;
using Termorai.Models.Obligations;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Obligations;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Obligations;

/// <summary>
/// Keeps the obligations of a document in step with the fields of its current version. A deadline the fields give
/// for the first time is created; one already in the past is not, as a contract that ended long ago has nothing left
/// to remind of. A deadline that exists is never moved or removed by the fields alone: the change waits on the
/// obligation until a person accepts it (<see cref="AcceptChangeAsync"/>) or declines it.
/// </summary>
public class ObligationManager : DomainService
{
    private readonly IObligationRepository _obligationRepository;
    private readonly WorkCalendarProvider _workCalendarProvider;
    private readonly ObligationEvidenceManager _obligationEvidenceManager;
    private readonly IExtractedFieldRepository _extractedFieldRepository;

    public ObligationManager(
        IObligationRepository obligationRepository,
        WorkCalendarProvider workCalendarProvider,
        ObligationEvidenceManager obligationEvidenceManager,
        IExtractedFieldRepository extractedFieldRepository
    )
    {
        _extractedFieldRepository = extractedFieldRepository;
        _obligationRepository = obligationRepository;
        _workCalendarProvider = workCalendarProvider;
        _obligationEvidenceManager = obligationEvidenceManager;
    }

    /// <returns>The obligations with a change that newly waits for a person.</returns>
    public async Task<IReadOnlyList<Obligation>> SyncAsync(
        ContractDocument document,
        DocumentVersion version,
        IReadOnlyCollection<ExtractedField> fields,
        DateTime now,
        CancellationToken cancellationToken = default
    )
    {
        if (document.CurrentVersionId != version.Id || version.DocumentId != document.Id)
        {
            return [];
        }

        var tenantId = document.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        var values = ToValues(fields.Where(f => f.DocumentVersionId == version.Id));
        var desired = ObligationDeriver.Derive(values);
        var all = await _obligationRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        var derivedByKind = all.Where(o => o.IsDerived).ToDictionary(o => o.Kind);

        var inserted = new List<Obligation>();
        var changed = new List<Obligation>();
        foreach (var derived in desired)
        {
            if (derivedByKind.Remove(derived.Kind, out var current))
            {
                current.RefreshSource(version.Id, derived.SourceFieldKeys, derived.IsHumanVerified);
                if (current.ProposeReschedule(derived.DueDate, now))
                {
                    changed.Add(current);
                }
            }
            else if (derived.DueDate >= DateOnly.FromDateTime(now))
            {
                inserted.Add(Obligation.CreateDerived(GuidGenerator.Create(), tenantId, document.Id, version.Id, derived.Kind, derived.DueDate,
                    derived.SourceFieldKeys, derived.IsHumanVerified, derived.ReminderDaysBefore));
            }
        }

        // What is left is no longer given by the fields.
        changed.AddRange(derivedByKind.Values.Where(o => o.ProposeRemoval(now)));

        foreach (var relative in all.Where(o => !o.IsDerived && o.Schedule.IsRelative))
        {
            if (ObligationDeriver.AnchorValue(values, relative.Anchor) is { } anchorValue
                && relative.ProposeReschedule(relative.Schedule.Resolve(anchorValue, calendar), now))
            {
                changed.Add(relative);
            }
        }

        // Only obligations that follow the fields were touched.
        await _obligationRepository.UpdateManyAsync(all.Where(o => o.IsDerived || o.Schedule.IsRelative), cancellationToken: cancellationToken);
        await _obligationRepository.InsertManyAsync(inserted, autoSave: true, cancellationToken);
        return changed;
    }

    /// <summary>Carries out the change a person accepted: the new date, or removing the obligation with its evidence.</summary>
    /// <returns>The obligation, or null when it was removed.</returns>
    public async Task<Obligation?> AcceptChangeAsync(Obligation obligation, CancellationToken cancellationToken = default)
    {
        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        if (obligation.AcceptChange(calendar).Kind == ObligationChangeKind.Remove)
        {
            await _obligationEvidenceManager.DeleteByObligationsAsync([obligation.Id], cancellationToken);
            await _obligationRepository.DeleteAsync(obligation, autoSave: true, cancellationToken);
            return null;
        }

        return await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
    }

    /// <summary>Moves the open obligations kept to business days after the workspace's holidays changed.</summary>
    /// <returns>How many due dates moved.</returns>
    public async Task<int> RealignAsync(CancellationToken cancellationToken = default)
    {
        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        var moved = (await _obligationRepository.GetOpenWithBusinessDayRuleAsync(cancellationToken)).Where(o => o.Realign(calendar)).ToList();
        await _obligationRepository.UpdateManyAsync(moved, autoSave: true, cancellationToken);
        return moved.Count;
    }

    /// <summary>The fixed date, or the contract date of the current version moved by the schedule's offset.</summary>
    public async Task<DateOnly> ResolveAsync(
        ContractDocument document,
        ObligationSchedule schedule,
        DateOnly? fixedDate,
        WorkCalendar calendar,
        CancellationToken cancellationToken = default
    )
    {
        if (!schedule.IsRelative)
        {
            return fixedDate ?? throw new BusinessException(ExceptionCodes.Obligation.InvalidState);
        }

        var fields = document.CurrentVersionId is { } versionId
            ? await _extractedFieldRepository.GetListByVersionAsync(versionId, cancellationToken)
            : [];
        var anchorValue = ObligationDeriver.AnchorValue(ToValues(fields), schedule.Anchor)
                          ?? throw new BusinessException(ExceptionCodes.Obligation.AnchorMissing);
        return schedule.Resolve(anchorValue, calendar);
    }

    public static IReadOnlyDictionary<string, ObligationFieldValue> ToValues(IEnumerable<ExtractedField> fields) =>
        fields.ToDictionary(f => f.FieldKey, f => new ObligationFieldValue(f.EffectiveValue, f.IsHumanVerified));
}
