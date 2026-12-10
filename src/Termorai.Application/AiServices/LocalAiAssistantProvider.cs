using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Extensions;

namespace Termorai.AiServices;

/// <summary>Sends the question and the retrieved passages to the local AI service and keeps only citations of offered passages.</summary>
public class LocalAiAssistantProvider : IAssistantProvider
{
    private readonly HttpClient _httpClient;

    public LocalAiAssistantProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AssistantAnswerResult> AnswerAsync(
        AssistantAnswerRequest request,
        string correlationId,
        CancellationToken cancellationToken = default
    )
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, LocalAiServiceConstants.AssistantAnswerPath)
        {
            Content = JsonContent.Create(request, options: JsonSerializerOptionsProvider.Web)
        };
        message.Headers.Add(LocalAiServiceConstants.CorrelationHeader, correlationId);

        try
        {
            using var response = await _httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return AssistantAnswerResult.Failed(LocalAiResponseClassifier.Classify(response.StatusCode));
            }

            var answer = await response.Content.ReadFromJsonAsync<AnswerResponse>(JsonSerializerOptionsProvider.Web, cancellationToken);
            if (answer is null
                || string.IsNullOrWhiteSpace(answer.Model)
                || answer.Model.Length > ProcessingConstants.ModelNameMaxLength
                || string.IsNullOrWhiteSpace(answer.PromptVersion)
                || answer.PromptVersion.Length > ProcessingConstants.VersionLabelMaxLength
                || (!answer.InsufficientEvidence && string.IsNullOrWhiteSpace(answer.Answer))
                || answer.Answer?.Length > LocalAiServiceConstants.MaxAnswerLength)
            {
                return AssistantAnswerResult.Failed(LocalAiResponseClassifier.InvalidResponse);
            }

            var offered = request.Sources.Select(s => s.Label).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var cited = (answer.Citations ?? []).Where(offered.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return AssistantAnswerResult.Success(answer.Answer ?? string.Empty, answer.InsufficientEvidence, cited, answer.Model, answer.PromptVersion);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AssistantAnswerResult.Failed(LocalAiResponseClassifier.Timeout);
        }
        catch (HttpRequestException)
        {
            return AssistantAnswerResult.Failed(LocalAiResponseClassifier.Unavailable);
        }
        catch (JsonException)
        {
            return AssistantAnswerResult.Failed(LocalAiResponseClassifier.InvalidResponse);
        }
    }

    private sealed record AnswerResponse(string? Answer, bool InsufficientEvidence, string[]? Citations, string? Model, string? PromptVersion);
}
