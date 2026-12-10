using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Extraction;

namespace Termorai.AiServices;

/// <summary>
/// Asks the local AI service for the contract fields. The answer is only shape-checked here; values are validated
/// per field type when they are stored, and anything without evidence is stored as "not found".
/// </summary>
public class LocalAiContractExtractionProvider : IContractExtractionProvider
{
    private readonly HttpClient _httpClient;

    public LocalAiContractExtractionProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ContractExtractionOutcome> ExtractAsync(
        ContractExtractionRequest request,
        string correlationId,
        CancellationToken cancellationToken = default
    )
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, LocalAiServiceConstants.ContractExtractPath)
        {
            Content = JsonContent.Create(request, options: JsonSerializerOptionsProvider.Web)
        };
        message.Headers.Add(LocalAiServiceConstants.CorrelationHeader, correlationId);

        try
        {
            using var response = await _httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return ContractExtractionOutcome.Failed(LocalAiResponseClassifier.Classify(response.StatusCode));
            }

            var answer = await response.Content.ReadFromJsonAsync<ExtractAnswer>(JsonSerializerOptionsProvider.Web, cancellationToken);
            if (answer is null
                || string.IsNullOrWhiteSpace(answer.Model)
                || answer.Model.Length > ProcessingConstants.ModelNameMaxLength
                || string.IsNullOrWhiteSpace(answer.PromptVersion)
                || answer.PromptVersion.Length > ProcessingConstants.VersionLabelMaxLength
                || answer.SchemaVersion != request.SchemaVersion
                || answer.Fields is null)
            {
                return ContractExtractionOutcome.Failed(LocalAiResponseClassifier.InvalidResponse);
            }

            var fields = answer.Fields
                .Where(f => !string.IsNullOrWhiteSpace(f.Key))
                .Select(f => new FieldExtractionValue(f.Key!, f.Value, f.Evidence, f.PageNumber, f.ChunkIndex, ParseQuality(f.Quality)))
                .ToList();
            var clauses = (answer.Clauses ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c.Excerpt))
                .Select(c => new ClauseExtractionValue(
                    Enum.TryParse<ClauseType>(c.ClauseType, ignoreCase: true, out var type) ? type : ClauseType.Other,
                    c.Heading, c.Excerpt!, c.PageNumber, c.ChunkIndex, ParseQuality(c.Quality) ?? ExtractionQuality.Low))
                .ToList();

            return ContractExtractionOutcome.Success(
                new ContractExtractionResult(answer.Model, answer.PromptVersion, answer.SchemaVersion!, answer.Truncated, fields, clauses));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ContractExtractionOutcome.Failed(LocalAiResponseClassifier.Timeout);
        }
        catch (HttpRequestException)
        {
            return ContractExtractionOutcome.Failed(LocalAiResponseClassifier.Unavailable);
        }
        catch (JsonException)
        {
            return ContractExtractionOutcome.Failed(LocalAiResponseClassifier.InvalidResponse);
        }
    }

    private static ExtractionQuality? ParseQuality(string? value) =>
        Enum.TryParse<ExtractionQuality>(value, ignoreCase: true, out var quality) && Enum.IsDefined(quality) ? quality : null;

    private sealed record FieldAnswer(string? Key, string? Value, string? Evidence, int? PageNumber, int? ChunkIndex, string? Quality);

    private sealed record ClauseAnswer(string? ClauseType, string? Heading, string? Excerpt, int? PageNumber, int? ChunkIndex, string? Quality);

    private sealed record ExtractAnswer(
        string? Model,
        string? PromptVersion,
        string? SchemaVersion,
        bool Truncated,
        FieldAnswer[]? Fields,
        ClauseAnswer[]? Clauses);
}
