namespace Termorai.Blobs;

public interface IDocumentFileInspector
{
    /// <summary>
    /// Detects the real document type from the content (file signature and, for DOCX, the package structure)
    /// instead of trusting the client's content type or file name. Returns <c>null</c> for unsupported content.
    /// </summary>
    DocumentFileInfo? Inspect(byte[] content);
}
