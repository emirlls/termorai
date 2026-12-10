using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

public class FakeAiReadinessProvider : IAiReadinessProvider, ISingletonDependency
{
    public Task<AiReadiness> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiReadiness(true, FakeAssistantProvider.ModelName, FakeEmbeddingProvider.ModelName));
}
