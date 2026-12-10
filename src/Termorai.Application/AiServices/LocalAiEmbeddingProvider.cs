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

/// <summary>Sends texts to the local AI service, which embeds them with the local embedding model.</summary>
public class LocalAiEmbeddingProvider : IEmbeddingProvider
{
    private readonly HttpClient _httpClient;

    public LocalAiEmbeddingProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<EmbeddingModelInfo> GetModelAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(LocalAiServiceConstants.EmbeddingInfoPath, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return EmbeddingModelInfo.Failed(LocalAiResponseClassifier.Classify(response.StatusCode));
            }

            var answer = await response.Content.ReadFromJsonAsync<InfoAnswer>(JsonSerializerOptionsProvider.Web, cancellationToken);
            return answer is null
                   || !IsValidName(answer.Model, EmbeddingConstants.ModelNameMaxLength)
                   || !IsValidName(answer.InputVersion, EmbeddingConstants.InputVersionMaxLength)
                   || answer.Dimensions != EmbeddingConstants.Dimensions
                ? EmbeddingModelInfo.Failed(LocalAiResponseClassifier.InvalidResponse)
                : EmbeddingModelInfo.Success(answer.Model!, answer.InputVersion!);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return EmbeddingModelInfo.Failed(LocalAiResponseClassifier.Timeout);
        }
        catch (HttpRequestException)
        {
            return EmbeddingModelInfo.Failed(LocalAiResponseClassifier.Unavailable);
        }
        catch (JsonException)
        {
            return EmbeddingModelInfo.Failed(LocalAiResponseClassifier.InvalidResponse);
        }
    }

    public async Task<EmbeddingResult> EmbedAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                LocalAiServiceConstants.EmbeddingsPath, request, JsonSerializerOptionsProvider.Web, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return EmbeddingResult.Failed(LocalAiResponseClassifier.Classify(response.StatusCode));
            }

            var answer = await response.Content.ReadFromJsonAsync<EmbeddingAnswer>(JsonSerializerOptionsProvider.Web, cancellationToken);
            if (answer is null
                || !IsValidName(answer.Model, EmbeddingConstants.ModelNameMaxLength)
                || !IsValidName(answer.InputVersion, EmbeddingConstants.InputVersionMaxLength)
                || answer.Embeddings is null
                || answer.Embeddings.Length != request.Inputs.Count
                || answer.Embeddings.Any(v => v is null || v.Length != EmbeddingConstants.Dimensions || !v.All(float.IsFinite)))
            {
                return EmbeddingResult.Failed(LocalAiResponseClassifier.InvalidResponse);
            }

            return EmbeddingResult.Success(answer.Model!, answer.InputVersion!, answer.Embeddings);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return EmbeddingResult.Failed(LocalAiResponseClassifier.Timeout);
        }
        catch (HttpRequestException)
        {
            return EmbeddingResult.Failed(LocalAiResponseClassifier.Unavailable);
        }
        catch (JsonException)
        {
            return EmbeddingResult.Failed(LocalAiResponseClassifier.InvalidResponse);
        }
    }

    private static bool IsValidName(string? value, int maxLength) => !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength;

    private sealed record InfoAnswer(string? Model, string? InputVersion, int Dimensions);

    private sealed record EmbeddingAnswer(string? Model, string? InputVersion, int Dimensions, float[][]? Embeddings);
}
