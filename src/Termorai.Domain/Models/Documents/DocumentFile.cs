using System.IO;

namespace Termorai.Models.Documents;

public sealed record DocumentFile(Stream Content, string FileName, string ContentType);
