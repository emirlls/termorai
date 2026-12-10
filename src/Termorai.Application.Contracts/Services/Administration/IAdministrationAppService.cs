using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Administration;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Administration;

public interface IAdministrationAppService : IApplicationService
{
    Task<ProcessingHealthDto> GetProcessingHealthAsync(CancellationToken cancellationToken = default);

    Task<AiModelProfileDto> GetModelProfileAsync(CancellationToken cancellationToken = default);

    Task<AiUsageMetricsDto> GetAiUsageAsync(AiUsageMetricsInput input, CancellationToken cancellationToken = default);
}
