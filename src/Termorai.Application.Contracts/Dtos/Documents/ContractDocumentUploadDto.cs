using System;
using Volo.Abp.Content;

namespace Termorai.Dtos.Documents;

/// <summary>A contract upload; only PDF and DOCX files are accepted and the content must match the extension.</summary>
public class ContractDocumentUploadDto
{
    public Guid CollectionId { get; set; }
    public string? Title { get; set; }
    public IRemoteStreamContent File { get; set; } = default!;
}
