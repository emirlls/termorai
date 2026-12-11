using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Termorai.Blobs;

/// <summary>An accepted evidence file: its content, safe name and real type.</summary>
public sealed record ProcessedEvidence(byte[] Content, string FileName, string ContentType);

/// <summary>
/// Accepts an evidence file only when its name claims a supported type and the content really is that type: PDF and
/// DOCX are inspected like contracts, PNG and JPEG by their signatures.
/// </summary>
public class EvidenceFileProcessor : ITransientDependency
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    private readonly IDocumentFileInspector _documentFileInspector;

    public EvidenceFileProcessor(IDocumentFileInspector documentFileInspector)
    {
        _documentFileInspector = documentFileInspector;
    }

    public async Task<ProcessedEvidence> ProcessAsync(string? fileName, Stream content, long maxSizeInBytes, CancellationToken cancellationToken = default)
    {
        var safeFileName = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (safeFileName.Length == 0 || safeFileName.Length > ObligationConstants.EvidenceFileNameMaxLength)
        {
            throw new BusinessException(ExceptionCodes.Document.InvalidFileName);
        }

        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (!ObligationConstants.EvidenceExtensions.Contains(extension))
        {
            throw Unsupported();
        }

        var bytes = await ReadWithLimitAsync(content, Math.Min(maxSizeInBytes, ContractDocumentConstants.HardMaxSizeInBytes), cancellationToken);
        if (bytes.Length == 0)
        {
            throw new BusinessException(ExceptionCodes.Document.Empty);
        }

        var contentType = Detect(bytes) ?? throw Unsupported();
        if (!Matches(extension, contentType))
        {
            throw Unsupported();
        }

        return new ProcessedEvidence(bytes, safeFileName, contentType);
    }

    private string? Detect(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(PngSignature))
        {
            return "image/png";
        }

        if (bytes.AsSpan().StartsWith(JpegSignature))
        {
            return "image/jpeg";
        }

        return _documentFileInspector.Inspect(bytes)?.ContentType;
    }

    private static bool Matches(string extension, string contentType) => extension switch
    {
        ".png" => contentType == "image/png",
        ".jpg" or ".jpeg" => contentType == "image/jpeg",
        ".pdf" => contentType == ContractDocumentConstants.PdfContentType,
        ".docx" => contentType == ContractDocumentConstants.DocxContentType,
        _ => false
    };

    private static async Task<byte[]> ReadWithLimitAsync(Stream content, long limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[ContractDocumentConstants.ReadBufferSize];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                throw new BusinessException(ExceptionCodes.Document.TooLarge)
                    .WithData(ExceptionDataKeys.MaxSizeInMegabytes, limit / (1024 * 1024));
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return buffer.ToArray();
    }

    private static BusinessException Unsupported() =>
        new BusinessException(ExceptionCodes.Obligation.EvidenceUnsupported)
            .WithData(ExceptionDataKeys.SupportedExtensions, string.Join(", ", ObligationConstants.EvidenceExtensions));
}
