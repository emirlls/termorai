using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.Models.Extraction;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

/// <summary>Answers with the configured field values (those of the synthetic service agreement by default).</summary>
public class FakeContractExtractionProvider : IContractExtractionProvider, ISingletonDependency
{
    public const string ModelName = "fake-chat";
    public const string PromptVersion = "fake-extract-v1";

    private readonly ConcurrentQueue<ContractExtractionOutcome> _results = new();

    public Dictionary<string, (string Value, int ChunkIndex)> Values { get; } = Defaults();

    public List<ContractExtractionRequest> Requests { get; } = [];

    /// <summary>The obligations suggested for every extraction; none by default.</summary>
    public List<ObligationSuggestionValue> Obligations { get; } = [];

    public bool ObligationsFailed { get; set; }

    public void Enqueue(ContractExtractionOutcome outcome) => _results.Enqueue(outcome);

    public static Dictionary<string, (string Value, int ChunkIndex)> Defaults() => new()
    {
        [ContractFieldCatalog.Keys.StartDate] = ("2026-01-01", 1),
        [ContractFieldCatalog.Keys.EndDate] = ("2026-12-31", 1),
        [ContractFieldCatalog.Keys.AutoRenewal] = ("true", 1),
        [ContractFieldCatalog.Keys.NoticePeriodDays] = ("15", 1),
        [ContractFieldCatalog.Keys.PaymentDays] = ("90", 2)
    };

    public Task<ContractExtractionOutcome> ExtractAsync(ContractExtractionRequest request, string correlationId, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        if (_results.TryDequeue(out var queued))
        {
            return Task.FromResult(queued);
        }

        var passages = request.Passages.ToDictionary(p => p.Index);
        var fields = Values
            .Select(v => new FieldExtractionValue(v.Key, v.Value.Value, passages.GetValueOrDefault(v.Value.ChunkIndex)?.Text,
                passages.GetValueOrDefault(v.Value.ChunkIndex)?.PageNumber, v.Value.ChunkIndex, ExtractionQuality.High))
            .ToList();
        return Task.FromResult(ContractExtractionOutcome.Success(
            new ContractExtractionResult(ModelName, PromptVersion, request.SchemaVersion, false, fields, [], Obligations.ToList(), ObligationsFailed)));
    }
}
