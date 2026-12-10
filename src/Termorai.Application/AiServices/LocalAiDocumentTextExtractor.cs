using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Extensions;

namespace Termorai.AiServices;

/// <summary>Sends a contract file to the local AI service, which parses it and splits it into traceable chunks.</summary>
public class LocalAiDocumentTextExtractor : IDocumentTextExtractor
{
    private readonly HttpClient _httpClient;

    public LocalAiDocumentTextExtractor(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DocumentTextExtractionResult> ExtractAsync(
        string fileName,
        string contentType,
        Stream content,
        string correlationId,
        CancellationToken cancellationToken = default
    )
    {
        using var fileContent = new StreamContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var form = new MultipartFormDataContent();
        form.Add(fileContent, LocalAiServiceConstants.MultipartFileField, fileName);
        using var request = new HttpRequestMessage(HttpMethod.Post, LocalAiServiceConstants.DocumentExtractPath) { Content = form };
        request.Headers.Add(LocalAiServiceConstants.CorrelationHeader, correlationId);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return DocumentTextExtractionResult.Failed(LocalAiResponseClassifier.Classify(response.StatusCode));
            }

            var answer = await response.Content.ReadFromJsonAsync<ExtractAnswer>(JsonSerializerOptionsProvider.Web, cancellationToken);
            if (answer is null
                || string.IsNullOrWhiteSpace(answer.ParserVersion)
                || answer.ParserVersion.Length > ProcessingConstants.VersionLabelMaxLength
                || answer.Pages is null
                || answer.Chunks is null
                || answer.Chunks.Length > ChunkConstants.MaxChunksPerVersion
                || answer.Chunks.Any(c => !IsValid(c))
                || answer.Chunks.Select(c => c.Index).Distinct().Count() != answer.Chunks.Length)
            {
                return DocumentTextExtractionResult.Failed(LocalAiResponseClassifier.InvalidResponse);
            }

            var language = answer.Language is { Length: > 0 and <= ContractDocumentConstants.LanguageMaxLength } ? answer.Language : null;
            return DocumentTextExtractionResult.Success(
                answer.ParserVersion,
                language,
                answer.Pages.Select(p => new ExtractedPage(p.PageNumber, p.Text ?? string.Empty)).ToList(),
                answer.Chunks.OrderBy(c => c.Index).Select(c => new ExtractedChunk(
                    c.Index, c.Text!, c.PageNumber, c.SectionHeading, c.ParagraphStart, c.ParagraphEnd,
                    c.StartOffset, c.EndOffset, c.ContentHash!.ToLowerInvariant(), c.TokenCount)).ToList(),
                (answer.Warnings ?? []).Where(w => !string.IsNullOrWhiteSpace(w)).ToList());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return DocumentTextExtractionResult.Failed(LocalAiResponseClassifier.Timeout);
        }
        catch (HttpRequestException)
        {
            return DocumentTextExtractionResult.Failed(LocalAiResponseClassifier.Unavailable);
        }
        catch (JsonException)
        {
            return DocumentTextExtractionResult.Failed(LocalAiResponseClassifier.InvalidResponse);
        }
    }

    private static bool IsValid(ChunkAnswer chunk) =>
        chunk.Index >= 0
        && !string.IsNullOrWhiteSpace(chunk.Text)
        && chunk.Text.Length <= ChunkConstants.TextMaxLength
        && chunk.ContentHash is { Length: ChunkConstants.ContentHashLength }
        && chunk.PageNumber is null or > 0
        && chunk.TokenCount >= 0;

    private sealed record PageAnswer(int? PageNumber, string? Text);

    private sealed record ChunkAnswer(
        int Index,
        string? Text,
        int? PageNumber,
        string? SectionHeading,
        int? ParagraphStart,
        int? ParagraphEnd,
        int? StartOffset,
        int? EndOffset,
        string? ContentHash,
        int TokenCount);

    private sealed record ExtractAnswer(string? ParserVersion, string? Language, PageAnswer[]? Pages, ChunkAnswer[]? Chunks, string[]? Warnings);
}
