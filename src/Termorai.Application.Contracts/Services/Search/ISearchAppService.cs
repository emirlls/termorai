using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Search;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Search;

public interface ISearchAppService : IApplicationService
{
    Task<SearchResponseDto> SearchAsync(SearchRequestDto input, CancellationToken cancellationToken = default);
}
