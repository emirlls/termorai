using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Managers.Documents;
using Termorai.Repositories.Conversations;
using Termorai.Repositories.Extraction;
using Termorai.Managers.Obligations;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Processing;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Risks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Documents;

/// <summary>
/// Removes a document with everything derived from it: text, chunks and vectors, fields, findings, obligations, conversations
/// about it, reviews and processing history. The files follow once the transaction commits.
/// </summary>
public class DocumentPurger : ITransientDependency
{
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IExtractedClauseRepository _extractedClauseRepository;
    private readonly IRiskFindingRepository _riskFindingRepository;
    private readonly IObligationRepository _obligationRepository;
    private readonly IReviewTaskRepository _reviewTaskRepository;
    private readonly IVersionChangeReviewRepository _versionChangeReviewRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IConversationMessageRepository _conversationMessageRepository;
    private readonly IDocumentProcessingRunRepository _documentProcessingRunRepository;
    private readonly ContractDocumentManager _contractDocumentManager;
    private readonly ObligationEvidenceManager _obligationEvidenceManager;
    private readonly IObligationProposalRepository _obligationProposalRepository;

    public DocumentPurger(
        IDocumentChunkRepository documentChunkRepository,
        IExtractedFieldRepository extractedFieldRepository,
        IExtractedClauseRepository extractedClauseRepository,
        IRiskFindingRepository riskFindingRepository,
        IObligationRepository obligationRepository,
        IReviewTaskRepository reviewTaskRepository,
        IVersionChangeReviewRepository versionChangeReviewRepository,
        IConversationRepository conversationRepository,
        IConversationMessageRepository conversationMessageRepository,
        IDocumentProcessingRunRepository documentProcessingRunRepository,
        ContractDocumentManager contractDocumentManager,
        ObligationEvidenceManager obligationEvidenceManager,
        IObligationProposalRepository obligationProposalRepository
    )
    {
        _documentChunkRepository = documentChunkRepository;
        _extractedFieldRepository = extractedFieldRepository;
        _extractedClauseRepository = extractedClauseRepository;
        _riskFindingRepository = riskFindingRepository;
        _obligationRepository = obligationRepository;
        _reviewTaskRepository = reviewTaskRepository;
        _versionChangeReviewRepository = versionChangeReviewRepository;
        _conversationRepository = conversationRepository;
        _conversationMessageRepository = conversationMessageRepository;
        _documentProcessingRunRepository = documentProcessingRunRepository;
        _contractDocumentManager = contractDocumentManager;
        _obligationEvidenceManager = obligationEvidenceManager;
        _obligationProposalRepository = obligationProposalRepository;
    }

    public async Task PurgeAsync(ContractDocument document, CancellationToken cancellationToken = default)
    {
        await _documentChunkRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _extractedFieldRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _extractedClauseRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _riskFindingRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _obligationEvidenceManager.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _obligationRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _obligationProposalRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _versionChangeReviewRepository.DeleteByDocumentAsync(document.Id, cancellationToken);
        await _reviewTaskRepository.DeleteByDocumentAsync(document.Id, cancellationToken);

        var conversations = await _conversationRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        await _conversationMessageRepository.DeleteByConversationsAsync(conversations.Select(c => c.Id).ToList(), cancellationToken);
        await _conversationRepository.HardDeleteAsync(conversations, autoSave: true, cancellationToken);

        var runs = await _documentProcessingRunRepository.GetListByDocumentAsync(document.Id, cancellationToken);
        await _documentProcessingRunRepository.DeleteManyAsync(runs, autoSave: true, cancellationToken);
        await _contractDocumentManager.DeleteAsync(document, cancellationToken);
    }
}
