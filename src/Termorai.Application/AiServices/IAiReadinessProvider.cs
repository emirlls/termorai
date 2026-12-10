using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;

namespace Termorai.AiServices;

public interface IAiReadinessProvider
{
    Task<AiReadiness> GetAsync(CancellationToken cancellationToken = default);
}
