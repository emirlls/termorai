using Termorai.Constants;
using Volo.Abp.Application.Dtos;

namespace Termorai.Dtos.Common;

/// <summary>Paging input of the list endpoints; the page size is capped by <see cref="PagingConstants.MaxPageSize"/>.</summary>
public class PagedListInput : PagedResultRequestDto
{
    public PagedListInput()
    {
        MaxResultCount = PagingConstants.DefaultPageSize;
    }
}
