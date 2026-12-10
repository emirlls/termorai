using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Extensions;

namespace Termorai.AiServices;

public class LocalAiReadinessProvider : IAiReadinessProvider
{
    private readonly HttpClient _httpClient;

    public LocalAiReadinessProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AiReadiness> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(LocalAiServiceConstants.ReadinessPath, cancellationToken);
            var answer = await response.Content.ReadFromJsonAsync<Answer>(JsonSerializerOptionsProvider.Web, cancellationToken);
            return new AiReadiness(response.IsSuccessStatusCode && answer?.Status == "ready", answer?.ChatModel, answer?.EmbeddingModel);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
                                              || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return new AiReadiness(false, null, null);
        }
    }

    private sealed record Answer(string? Status, string? ChatModel, string? EmbeddingModel);
}
