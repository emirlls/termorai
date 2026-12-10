using System.IO;
using System.IO.Compression;
using System.Text;

namespace Termorai;

/// <summary>Smallest files that pass the contract type checks, plus look-alikes that must not.</summary>
public static class TestDocuments
{
    public static byte[] Pdf { get; } = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n<<>>\nendobj\ntrailer\n<<>>\n%%EOF\n");

    public static byte[] Docx { get; } = CreateZip("[Content_Types].xml", "word/document.xml");

    /// <summary>A ZIP archive that is not a Word document.</summary>
    public static byte[] Zip { get; } = CreateZip("readme.txt");

    /// <summary>The start of a Windows executable.</summary>
    public static byte[] Executable { get; } = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];

    private static byte[] CreateZip(params string[] entries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(entry).Open());
                writer.Write("<xml/>");
            }
        }

        return stream.ToArray();
    }
}
