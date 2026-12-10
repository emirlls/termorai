using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;

namespace Termorai.AiServices;

/// <summary>Extracts structured contract fields and clauses with the local chat model, each with its evidence.</summary>
public interface IContractExtractionProvider
{
    Task<ContractExtractionOutcome> ExtractAsync(ContractExtractionRequest request, string correlationId, CancellationToken cancellationToken = default);
}
