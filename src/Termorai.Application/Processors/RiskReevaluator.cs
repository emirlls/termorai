using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Managers.Risks;
using Termorai.Models.Risks;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Processing;
using Volo.Abp.DependencyInjection;

namespace Termorai.Processors;

/// <summary>Evaluates the rules of a version again, e.g. after a human corrected a field, in the caller's transaction.</summary>
public class RiskReevaluator : ITransientDependency
{
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly RiskManager _riskManager;

    public RiskReevaluator(
        IExtractedFieldRepository extractedFieldRepository,
        IDocumentChunkRepository documentChunkRepository,
        RiskManager riskManager
    )
    {
        _extractedFieldRepository = extractedFieldRepository;
        _documentChunkRepository = documentChunkRepository;
        _riskManager = riskManager;
    }

    public async Task ReevaluateAsync(DocumentVersion version, CancellationToken cancellationToken = default)
    {
        var fields = await _extractedFieldRepository.GetListByVersionAsync(version.Id, cancellationToken);
        var chunks = await _documentChunkRepository.GetListByVersionAsync(version.Id, cancellationToken);
        var input = new RiskEvaluationInput(
            fields.ToDictionary(f => f.FieldKey, f => f.EffectiveValue),
            chunks.Select(c => new RiskTextPassage(c.Id, c.PageNumber, c.Text)).ToList());
        await _riskManager.EvaluateAsync(version, input, cancellationToken);
    }
}
