using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Search;
using Termorai.Permissions.Documents;
using Termorai.Services.Search;
using Volo.Abp;

namespace Termorai.Controllers.Search;

[Authorize(DocumentPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class SearchController : TermoraiController, ISearchAppService
{
    private readonly ISearchAppService _searchAppService;

    public SearchController(ISearchAppService searchAppService)
    {
        _searchAppService = searchAppService;
    }

    /// <summary>Keyword, semantic or hybrid search over the current versions of the documents the user may read.</summary>
    [HttpPost("search")]
    public async Task<SearchResponseDto> SearchAsync(SearchRequestDto input, CancellationToken cancellationToken = default)
        => await _searchAppService.SearchAsync(input, cancellationToken);
}
