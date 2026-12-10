using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Audit;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Audit;

public interface IAuditAppService : IApplicationService
{
    Task<PagedResultDto<AuditEntryDto>> GetListAsync(AuditEntryListInput input, CancellationToken cancellationToken = default);
}
