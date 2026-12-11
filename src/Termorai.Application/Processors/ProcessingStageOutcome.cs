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

    /// <summary>AI obligation suggestions the stored field extraction left waiting for review.</summary>
    public int SuggestionsWaiting { get; set; }

    public static ProcessingStageOutcome Failed(AiServiceFailure failure) => new(failure);
}
