using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Termorai.Constants;

namespace Termorai.Blobs;

/// <summary>A contract file type the platform accepts.</summary>
public sealed record DocumentFileInfo(string Extension, string ContentType)
{
    public static readonly DocumentFileInfo Pdf = new(ContractDocumentConstants.PdfExtension, ContractDocumentConstants.PdfContentType);
    public static readonly DocumentFileInfo Docx = new(ContractDocumentConstants.DocxExtension, ContractDocumentConstants.DocxContentType);

    public static IReadOnlyList<DocumentFileInfo> Supported { get; } = [Pdf, Docx];

    /// <summary>The supported type the file name claims through its extension, or <c>null</c>.</summary>
    public static DocumentFileInfo? FromFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var extension = Path.GetExtension(fileName);
        return Supported.FirstOrDefault(document => string.Equals(document.Extension, extension, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether the declared content type is acceptable for <paramref name="document"/>: its own type, the generic
    /// binary type, or none at all. The real type is always decided from the content afterwards.
    /// </summary>
    public static bool IsAcceptableContentType(DocumentFileInfo document, string? contentType)
    {
        return string.IsNullOrWhiteSpace(contentType)
               || string.Equals(contentType, document.ContentType, StringComparison.OrdinalIgnoreCase)
               || string.Equals(contentType, ContractDocumentConstants.GenericBinaryContentType, StringComparison.OrdinalIgnoreCase);
    }
}
