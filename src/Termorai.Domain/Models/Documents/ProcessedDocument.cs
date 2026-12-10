using Termorai.Blobs;

namespace Termorai.Models.Documents;

public sealed record ProcessedDocument(byte[] Content, DocumentFileInfo Info, string FileName, string Sha256);
