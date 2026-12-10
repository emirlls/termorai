using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Constants;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Termorai.HealthChecks;

/// <summary>
/// Asks the local AI service whether its model is loaded and answering. Reported on <c>/health/ready</c> only:
/// the API keeps serving (AI work just waits in the queue) while the model is still being pulled or restarted.
/// </summary>
public class LocalAiHealthCheck : IHealthCheck
{
    public const string HttpClientName = LocalAiServiceConstants.HealthCheckName;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<LocalAiServiceOptions> _options;

    public LocalAiHealthCheck(IHttpClientFactory httpClientFactory, IOptions<LocalAiServiceOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            var readinessUri = new Uri(LocalAiServiceUrlValidator.Validate(_options.Value.BaseUrl), LocalAiServiceConstants.ReadinessPath);
            using var response = await client.GetAsync(readinessUri, cancellationToken);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy($"The local AI service is not ready ({(int)response.StatusCode}).");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return HealthCheckResult.Unhealthy("The local AI service is not reachable.", ex);
        }
    }
}
