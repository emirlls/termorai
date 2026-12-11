using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Extraction;
using Termorai.Entities.Obligations;
using Termorai.Obligations;
using Termorai.Repositories.Obligations;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Obligations;

/// <summary>
/// Keeps the derived obligations of a document in step with the fields of its current version. A derived
/// obligation that no longer follows from the fields is removed while open; one someone completed or dismissed is
/// kept as a record. A new deadline already in the past is not created: a contract that ended long ago has nothing
/// left to remind of.
/// </summary>
public class ObligationManager : DomainService
{
    private readonly IObligationRepository _obligationRepository;

    public ObligationManager(IObligationRepository obligationRepository)
    {
        _obligationRepository = obligationRepository;
    }

    public async Task SyncDerivedAsync(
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
        var desired = ObligationDeriver.Derive(fields
            .Where(f => f.DocumentVersionId == version.Id)
            .ToDictionary(f => f.FieldKey, f => new ObligationFieldValue(f.EffectiveValue, f.IsHumanVerified)));
        var existing = (await _obligationRepository.GetListByDocumentAsync(document.Id, cancellationToken))
            .Where(o => o.IsDerived)
            .ToList();

        var inserted = new List<Obligation>();
        var updated = new List<Obligation>();
        foreach (var derived in desired)
        {
            var current = existing.FirstOrDefault(o => o.Kind == derived.Kind);
            if (current is not null)
            {
                current.ApplyDerived(version.Id, derived.DueDate, derived.SourceFieldKeys, derived.IsHumanVerified);
                updated.Add(current);
            }
            else if (derived.DueDate >= today)
            {
                inserted.Add(Obligation.CreateDerived(GuidGenerator.Create(), tenantId, document.Id, version.Id, derived.Kind, derived.DueDate,
                    derived.SourceFieldKeys, derived.IsHumanVerified, derived.ReminderDaysBefore));
            }
        }

        var desiredKinds = desired.Select(d => d.Kind).ToHashSet();
        var stale = existing.Where(o => !desiredKinds.Contains(o.Kind) && o.Status == Enums.ObligationStatus.Open).ToList();

        await _obligationRepository.DeleteManyAsync(stale, cancellationToken: cancellationToken);
        await _obligationRepository.UpdateManyAsync(updated, cancellationToken: cancellationToken);
        await _obligationRepository.InsertManyAsync(inserted, autoSave: true, cancellationToken);
    }
}
