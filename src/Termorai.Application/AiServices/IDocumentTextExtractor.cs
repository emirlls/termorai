using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;

namespace Termorai.AiServices;

/// <summary>Extracts page text, language and traceable chunks from a contract file. No model is involved.</summary>
public interface IDocumentTextExtractor
{
    Task<DocumentTextExtractionResult> ExtractAsync(
        string fileName,
        string contentType,
        Stream content,
        string correlationId,
        CancellationToken cancellationToken = default);
}
