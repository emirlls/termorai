using System;

namespace Termorai.Search;

/// <summary>A document version the user may search, with what a result needs to show.</summary>
public sealed record SearchableVersion(Guid DocumentId, Guid DocumentVersionId, Guid CollectionId, string Title, string? Language);
