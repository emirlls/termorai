using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

/// <summary>
/// Returns the synthetic text registered for a file name (the service agreement by default), one chunk per section.
/// Failures can be queued; <see cref="CallCount"/> shows how often the "parser" ran.
/// </summary>
public class FakeDocumentTextExtractor : IDocumentTextExtractor, ISingletonDependency
{
    public const string ParserVersion = "fake-parser-v1";

    private readonly ConcurrentDictionary<string, IReadOnlyList<IReadOnlyList<SyntheticContracts.Section>>> _texts = new();
    private readonly ConcurrentQueue<DocumentTextExtractionResult> _results = new();

    public int CallCount { get; private set; }

    public void Register(string fileName, IReadOnlyList<IReadOnlyList<SyntheticContracts.Section>> pages) => _texts[fileName] = pages;

    public void Enqueue(DocumentTextExtractionResult result) => _results.Enqueue(result);

    public Task<DocumentTextExtractionResult> ExtractAsync(
        string fileName,
        string contentType,
        Stream content,
        string correlationId,
        CancellationToken cancellationToken = default
    )
    {
        CallCount++;
        if (_results.TryDequeue(out var queued))
        {
            return Task.FromResult(queued);
        }

        var pages = _texts.GetValueOrDefault(fileName, SyntheticContracts.ServiceAgreement);
        var extractedPages = new List<ExtractedPage>();
        var chunks = new List<ExtractedChunk>();
        for (var page = 0; page < pages.Count; page++)
        {
            extractedPages.Add(new ExtractedPage(page + 1, string.Join("\n", pages[page].Select(s => $"{s.Heading}\n{s.Text}"))));
            foreach (var section in pages[page])
            {
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(section.Text))).ToLowerInvariant();
                chunks.Add(new ExtractedChunk(chunks.Count, section.Text, page + 1, section.Heading, chunks.Count, chunks.Count, 0, section.Text.Length, hash,
                    section.Text.Split(' ').Length));
            }
        }

        return Task.FromResult(DocumentTextExtractionResult.Success(ParserVersion, "tr", extractedPages, chunks, []));
    }
}
