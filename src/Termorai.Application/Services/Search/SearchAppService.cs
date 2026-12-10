using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Search;
using Termorai.Permissions.Documents;
using Termorai.Search;
using Volo.Abp.Users;

namespace Termorai.Services.Search;

[Authorize(DocumentPermissions.Default)]
public class SearchAppService : TermoraiAppService, ISearchAppService
{
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly HybridSearchService _hybridSearchService;

    public SearchAppService(CollectionAccessResolver collectionAccessResolver, HybridSearchService hybridSearchService)
    {
        _collectionAccessResolver = collectionAccessResolver;
        _hybridSearchService = hybridSearchService;
    }

    /// <remarks>The filters only narrow the user's own scope; they never widen it.</remarks>
    public async Task<SearchResponseDto> SearchAsync(SearchRequestDto input, CancellationToken cancellationToken = default)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var versions = await _hybridSearchService.GetSearchableVersionsAsync(scope, input.CollectionId, input.DocumentId, cancellationToken);
        var result = await _hybridSearchService.SearchAsync(
            input.Query.Trim(), input.Mode, versions, input.MaxResultCount ?? SearchConstants.DefaultResultCount, CurrentTenant.Id, cancellationToken);

        return new SearchResponseDto(
            input.Mode,
            result.SemanticAvailable,
            result.Chunks
                .Select(r => new SearchResultDto(
                    r.Chunk.Id, r.Version.DocumentId, r.Version.DocumentVersionId, r.Version.Title, r.Version.CollectionId,
                    r.Chunk.PageNumber, r.Chunk.SectionHeading, Snippet(r.Chunk.Text), r.Score))
                .ToList());
    }

    private static string Snippet(string text) =>
        text.Length <= SearchConstants.SnippetLength ? text : text[..SearchConstants.SnippetLength].TrimEnd() + "…";
}
