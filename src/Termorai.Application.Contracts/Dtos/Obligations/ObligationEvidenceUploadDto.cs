using Volo.Abp.Content;

namespace Termorai.Dtos.Obligations;

/// <summary>A file showing the obligation was met: PDF, DOCX, PNG or JPEG.</summary>
public class ObligationEvidenceUploadDto
{
    public IRemoteStreamContent File { get; set; } = default!;
}
