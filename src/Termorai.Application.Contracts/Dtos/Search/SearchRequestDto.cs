using System;
using Termorai.Enums;

namespace Termorai.Dtos.Search;

/// <summary>Searches the current versions of the documents the user may read, optionally within one collection or document.</summary>
public record SearchRequestDto(
    string Query,
    SearchMode Mode,
    Guid? CollectionId,
    Guid? DocumentId,
    int? MaxResultCount
);
