using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Models.Documents;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Termorai.Blobs;

/// <summary>
/// Reads an uploaded contract within its size limit and accepts it only when the file name claims a supported type
/// and the content really is that type, so a renamed executable or archive never reaches storage or the AI service.
/// </summary>
public class DocumentUploadProcessor : ITransientDependency
{
    private readonly IDocumentFileInspector _documentFileInspector;

    public DocumentUploadProcessor(IDocumentFileInspector documentFileInspector)
    {
        _documentFileInspector = documentFileInspector;
    }

    /// <param name="maxSizeInBytes">The workspace limit; never above <see cref="ContractDocumentConstants.HardMaxSizeInBytes"/>.</param>
    public async Task<ProcessedDocument> ProcessAsync(
        string? fileName,
        Stream content,
        long maxSizeInBytes,
        CancellationToken cancellationToken = default
    )
    {
        var safeFileName = GetSafeFileName(fileName);
        var claimedType = DocumentFileInfo.FromFileName(safeFileName) ?? throw UnsupportedFormat();

        var limit = Math.Min(maxSizeInBytes, ContractDocumentConstants.HardMaxSizeInBytes);
        var bytes = await ReadWithLimitAsync(content, limit, cancellationToken);
        if (bytes.Length == 0)
        {
            throw new BusinessException(ExceptionCodes.Document.Empty);
        }

        var actualType = _documentFileInspector.Inspect(bytes);
        if (actualType != claimedType)
        {
            throw UnsupportedFormat();
        }

        var sha256 = Convert.ToHexString(SHA256.HashData(bytes));
        return new ProcessedDocument(bytes, actualType, safeFileName, sha256);
    }

    private static string GetSafeFileName(string? fileName)
    {
        var safeFileName = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (safeFileName.Length == 0 || safeFileName.Length > ContractDocumentConstants.FileNameMaxLength)
        {
            throw new BusinessException(ExceptionCodes.Document.InvalidFileName);
        }

        return safeFileName;
    }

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

    private static BusinessException UnsupportedFormat()
    {
        return new BusinessException(ExceptionCodes.Document.UnsupportedFormat)
            .WithData(ExceptionDataKeys.SupportedExtensions, string.Join(", ", ContractDocumentConstants.SupportedExtensions));
    }
}
