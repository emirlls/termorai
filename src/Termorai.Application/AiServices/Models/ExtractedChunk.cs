namespace Termorai.AiServices.Models;

/// <param name="StartOffset">Character offset of the chunk within its page text.</param>
public sealed record ExtractedChunk(
    int Index,
    string Text,
    int? PageNumber,
    string? SectionHeading,
    int? ParagraphStart,
    int? ParagraphEnd,
    int? StartOffset,
    int? EndOffset,
    string ContentHash,
    int TokenCount
);
