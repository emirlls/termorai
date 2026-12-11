using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Managers.Obligations;
using Termorai.Obligations;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace Termorai.Processors;

/// <summary>Derives the obligations of a version from its effective fields again, in the caller's transaction.</summary>
public class ObligationSynchronizer : ITransientDependency
{
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly ObligationManager _obligationManager;
    private readonly ObligationChangeNotifier _obligationChangeNotifier;
    private readonly IClock _clock;

    public ObligationSynchronizer(
        IContractDocumentRepository contractDocumentRepository,
        IExtractedFieldRepository extractedFieldRepository,
        ObligationManager obligationManager,
        ObligationChangeNotifier obligationChangeNotifier,
        IClock clock
    )
    {
        _obligationChangeNotifier = obligationChangeNotifier;
        _contractDocumentRepository = contractDocumentRepository;
        _extractedFieldRepository = extractedFieldRepository;
        _obligationManager = obligationManager;
        _clock = clock;
    }

    /// <summary>Changes the fields call for wait for a person, who is told about them.</summary>
    public async Task SyncAsync(DocumentVersion version, CancellationToken cancellationToken = default)
    {
        var document = await _contractDocumentRepository.GetAsync(version.DocumentId, cancellationToken: cancellationToken);
        var fields = await _extractedFieldRepository.GetListByVersionAsync(version.Id, cancellationToken);
        var changed = await _obligationManager.SyncAsync(document, version, fields, _clock.Now, cancellationToken);
        await _obligationChangeNotifier.NotifyAsync(document, changed, cancellationToken);
    }
}
