using System;
using System.IO;
using System.IO.Compression;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Termorai.Blobs;

public class DocumentFileInspector : IDocumentFileInspector, ISingletonDependency
{
    private static readonly byte[] PdfSignature = "%PDF"u8.ToArray();
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    public DocumentFileInfo? Inspect(byte[] content)
    {
        if (content.AsSpan().StartsWith(PdfSignature))
        {
            return DocumentFileInfo.Pdf;
        }

        return content.AsSpan().StartsWith(ZipSignature) && IsWordPackage(content) ? DocumentFileInfo.Docx : null;
    }

    /// <summary>
    /// A DOCX is a ZIP package with a content-type manifest and the main document part. The archive directory is
    /// checked against decompression bombs (entry count, total uncompressed size, compression ratio) before any part
    /// is ever read by the parser.
    /// </summary>
    private static bool IsWordPackage(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            EnsureSafeArchive(archive);
            return archive.GetEntry(ContractDocumentConstants.DocxContentTypesEntry) is not null
                   && archive.GetEntry(ContractDocumentConstants.DocxDocumentEntry) is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static void EnsureSafeArchive(ZipArchive archive)
    {
        if (archive.Entries.Count > ContractDocumentConstants.DocxMaxEntries)
        {
            throw new BusinessException(ExceptionCodes.Document.UnsafeArchive);
        }

        long totalUncompressed = 0;
        foreach (var entry in archive.Entries)
        {
            totalUncompressed += entry.Length;
            var ratio = entry.CompressedLength == 0 ? 0 : entry.Length / entry.CompressedLength;
            if (totalUncompressed > ContractDocumentConstants.DocxMaxUncompressedBytes
                || ratio > ContractDocumentConstants.DocxMaxCompressionRatio)
            {
                throw new BusinessException(ExceptionCodes.Document.UnsafeArchive);
            }
        }
    }
}
