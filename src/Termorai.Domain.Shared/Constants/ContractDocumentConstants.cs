using System.Collections.Generic;

namespace Termorai.Constants;

public static class ContractDocumentConstants
{
    public const string ContainerName = "contract-documents";

    public const int TitleMaxLength = 256;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 100;
    public const int BlobNameMaxLength = 128;
    public const int Sha256Length = 64;
    public const int LanguageMaxLength = 8;
    public const int StatusMaxLength = 32;
    public const int ReadBufferSize = 81_920;

    /// <summary>Upper bound of every upload whatever the workspace setting; the HTTP request limit is sized for it.</summary>
    public const long HardMaxSizeInBytes = WorkspaceSettingsConstants.MaxUploadSizeInMegabytes * 1024L * 1024L;

    /// <summary>Multipart overhead allowed on top of the file itself.</summary>
    public const long RequestSizeLimitInBytes = HardMaxSizeInBytes + 1024L * 1024L;

    public const string PdfExtension = ".pdf";
    public const string DocxExtension = ".docx";
    public const string PdfContentType = "application/pdf";
    public const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>Generic type some clients send for any binary file; the real type is then decided from the content.</summary>
    public const string GenericBinaryContentType = "application/octet-stream";

    public const string DocxContentTypesEntry = "[Content_Types].xml";
    public const string DocxDocumentEntry = "word/document.xml";

    /// <summary>Decompression-bomb guards for DOCX packages: entry count and total uncompressed size.</summary>
    public const int DocxMaxEntries = 2_000;
    public const long DocxMaxUncompressedBytes = 200L * 1024L * 1024L;

    /// <summary>Highest compression ratio of a single entry; text-heavy XML rarely exceeds 30.</summary>
    public const int DocxMaxCompressionRatio = 100;

    /// <summary>Page text of a version (JSON) is stored beside the original under this prefix.</summary>
    public const string PagesBlobPrefix = "pages-";

    public static IReadOnlyList<string> SupportedExtensions { get; } = [PdfExtension, DocxExtension];
}
