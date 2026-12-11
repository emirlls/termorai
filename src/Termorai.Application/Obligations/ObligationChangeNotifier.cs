using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.LiveUpdates;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;

namespace Termorai.Obligations;

/// <summary>
/// Tells the people responsible that a contract's fields call for changes to its obligations: one notice per person
/// and document, however many obligations changed.
/// </summary>
public class ObligationChangeNotifier : ITransientDependency
{
    private readonly ObligationRecipientResolver _recipientResolver;
    private readonly ILocalEventBus _localEventBus;

    public ObligationChangeNotifier(ObligationRecipientResolver recipientResolver, ILocalEventBus localEventBus)
    {
        _recipientResolver = recipientResolver;
        _localEventBus = localEventBus;
    }

    public async Task NotifyAsync(ContractDocument document, IReadOnlyCollection<Obligation> changed, CancellationToken cancellationToken = default)
    {
        if (changed.Count == 0)
        {
            return;
        }

        var recipients = await _recipientResolver.ResolveAsync(changed, new Dictionary<System.Guid, ContractDocument> { [document.Id] = document },
            cancellationToken);
        foreach (var userId in recipients.Values.SelectMany(ids => ids).Distinct())
        {
            await _localEventBus.PublishAsync(new WorkFinishedEto(
                userId, document.TenantId, LiveEventKind.ObligationChanges, document.Id, document.Title, Succeeded: true, FailureCode: null));
        }
    }
}
