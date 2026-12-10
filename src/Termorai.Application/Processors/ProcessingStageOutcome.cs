using Termorai.AiServices.Models;
using Termorai.Models.Extraction;

namespace Termorai.Processors;

/// <summary>What a stage produced outside the transaction; applied to the database in the result transaction.</summary>
public sealed record ProcessingStageOutcome(
    AiServiceFailure? Failure,
    DocumentTextExtractionResult? Text = null,
    EmbeddingBatch? Embeddings = null,
    ContractExtractionResult? Extraction = null
)
{
    public bool Succeeded => Failure is null;

    public static ProcessingStageOutcome Failed(AiServiceFailure failure) => new(failure);
}
