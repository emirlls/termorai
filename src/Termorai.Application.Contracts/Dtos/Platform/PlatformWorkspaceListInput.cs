using Termorai.Dtos.Common;

namespace Termorai.Dtos.Platform;

public class PlatformWorkspaceListInput : PagedListInput
{
    /// <summary>Text searched in the workspace name.</summary>
    public string? Filter { get; set; }
}
