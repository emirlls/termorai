using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Search;

/// <param name="SemanticAvailable">False when the embedding model could not be reached and only keyword results are shown.</param>
public record SearchResponseDto(
    SearchMode Mode,
    bool SemanticAvailable,
    IReadOnlyList<SearchResultDto> Results
);
