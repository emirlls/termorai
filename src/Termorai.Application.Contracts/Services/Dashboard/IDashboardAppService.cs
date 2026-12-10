using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Dashboard;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Dashboard;

public interface IDashboardAppService : IApplicationService
{
    /// <summary>Figures of the documents the current user may access.</summary>
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
}
