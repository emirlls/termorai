using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Platform;

public interface IPlatformAuditAppService : IApplicationService
{
    Task<PagedResultDto<PlatformAuditEntryDto>> GetListAsync(PlatformAuditEntryListInput input, CancellationToken cancellationToken = default);
}
