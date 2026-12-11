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
/// Keeps the obligations of a document in step with the fields of its current version. A derived obligation that
/// no longer follows from the fields is removed while open; one someone completed or dismissed is kept as a record.
/// A new deadline already in the past is not created: a contract that ended long ago has nothing left to remind of.
/// Open manual obligations counted from a contract date follow that date.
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

    public async Task SyncAsync(
        ContractDocument document,
        DocumentVersion version,
        IReadOnlyCollection<ExtractedField> fields,
        DateOnly today,
        CancellationToken cancellationToken = default
    )
    {
        if (document.CurrentVersionId != version.Id || version.DocumentId != document.Id)
        {
            return;
        }

        var tenantId = document.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        var values = ToValues(fields.Where(f => f.DocumentVersionId == version.Id));
        var desired = ObligationDeriver.Derive(values);
        var all = await _obligationRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        var existing = all.Where(o => o.IsDerived).ToList();

        var inserted = new List<Obligation>();
        var updated = new List<Obligation>();
        foreach (var derived in desired)
        {
            var current = existing.FirstOrDefault(o => o.Kind == derived.Kind);
            if (current is not null)
            {
                current.ApplyDerived(version.Id, derived.DueDate, derived.SourceFieldKeys, derived.IsHumanVerified, calendar);
                updated.Add(current);
            }
            else if (derived.DueDate >= today)
            {
                inserted.Add(Obligation.CreateDerived(GuidGenerator.Create(), tenantId, document.Id, version.Id, derived.Kind, derived.DueDate,
                    derived.SourceFieldKeys, derived.IsHumanVerified, derived.ReminderDaysBefore));
            }
        }

        foreach (var relative in all.Where(o => !o.IsDerived && o.Schedule.IsRelative))
        {
            if (ObligationDeriver.AnchorValue(values, relative.Anchor) is { } anchorValue)
            {
                relative.ApplyAnchor(anchorValue, calendar);
                updated.Add(relative);
            }
        }

        var desiredKinds = desired.Select(d => d.Kind).ToHashSet();
        var stale = existing.Where(o => !desiredKinds.Contains(o.Kind) && o.Status == ObligationStatus.Open).ToList();

        await _obligationEvidenceManager.DeleteByObligationsAsync(stale.Select(o => o.Id).ToList(), cancellationToken);
        await _obligationRepository.DeleteManyAsync(stale, cancellationToken: cancellationToken);
        await _obligationRepository.UpdateManyAsync(updated, cancellationToken: cancellationToken);
        await _obligationRepository.InsertManyAsync(inserted, autoSave: true, cancellationToken);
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
