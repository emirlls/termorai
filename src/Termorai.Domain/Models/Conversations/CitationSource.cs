using System;

namespace Termorai.Models.Conversations;

/// <summary>A retrieved passage offered to the model under <see cref="Label"/>.</summary>
public sealed record CitationSource(
    string Label,
    Guid ChunkId,
    Guid DocumentId,
    Guid DocumentVersionId,
    int? PageNumber,
    string? SectionHeading,
    string Text);
