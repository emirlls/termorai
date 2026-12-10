using Termorai.Models.Extraction;

namespace Termorai.AiServices.Models;

public sealed record ContractExtractionOutcome(ContractExtractionResult? Result, AiServiceFailure? Failure)
{
    public bool Succeeded => Failure is null;

    public static ContractExtractionOutcome Success(ContractExtractionResult result) => new(result, null);

    public static ContractExtractionOutcome Failed(AiServiceFailure failure) => new(null, failure);
}
