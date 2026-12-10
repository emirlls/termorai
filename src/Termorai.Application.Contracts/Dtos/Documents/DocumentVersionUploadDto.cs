using Volo.Abp.Content;

namespace Termorai.Dtos.Documents;

/// <summary>A new version of an existing contract; the same file as an earlier version is refused.</summary>
public class DocumentVersionUploadDto
{
    public IRemoteStreamContent File { get; set; } = default!;
}
