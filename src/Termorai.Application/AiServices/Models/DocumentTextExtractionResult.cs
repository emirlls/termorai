using System.Collections.Generic;

namespace Termorai.AiServices.Models;

public sealed record DocumentTextExtractionResult(
    string? ParserVersion,
    string? Language,
    IReadOnlyList<ExtractedPage>? Pages,
    IReadOnlyList<ExtractedChunk>? Chunks,
    IReadOnlyList<string>? Warnings,
    AiServiceFailure? Failure
)
{
    public bool Succeeded => Failure is null;

    public static DocumentTextExtractionResult Success(
        string parserVersion,
        string? language,
        IReadOnlyList<ExtractedPage> pages,
        IReadOnlyList<ExtractedChunk> chunks,
        IReadOnlyList<string> warnings
    ) => new(parserVersion, language, pages, chunks, warnings, null);

    public static DocumentTextExtractionResult Failed(AiServiceFailure failure) => new(null, null, null, null, null, failure);
}
