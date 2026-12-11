using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Processors;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Obligations;
using Volo.Abp.DependencyInjection;

namespace Termorai.Obligations;

/// <summary>
/// Derives the obligations of analysed documents in the current workspace that have none, such as documents
/// processed before obligations existed. Safe to run again: a document whose fields give no deadline is only read.
/// </summary>
public class ObligationBackfiller : ITransientDependency
{
    private readonly IObligationRepository _obligationRepository;
    private readonly IDocumentVersionRepository _documentVersionRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly ObligationSynchronizer _obligationSynchronizer;

    public ObligationBackfiller(
        IObligationRepository obligationRepository,
        IDocumentVersionRepository documentVersionRepository,
        IContractDocumentRepository contractDocumentRepository,
        ObligationSynchronizer obligationSynchronizer
    )
    {
        _obligationRepository = obligationRepository;
        _documentVersionRepository = documentVersionRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _obligationSynchronizer = obligationSynchronizer;
    }

    public async Task BackfillAsync(CancellationToken cancellationToken = default)
    {
        var ids = await _obligationRepository.GetDocumentIdsWithoutDerivedAsync(ObligationConstants.BackfillBatchSize, cancellationToken);
        foreach (var id in ids)
        {
            var document = await _contractDocumentRepository.GetAsync(id, cancellationToken: cancellationToken);
            var version = await _documentVersionRepository.GetAsync(document.CurrentVersionId!.Value, cancellationToken: cancellationToken);
            await _obligationSynchronizer.SyncAsync(version, cancellationToken);
        }
    }
}
