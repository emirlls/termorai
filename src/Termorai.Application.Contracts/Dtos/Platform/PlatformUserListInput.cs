using Termorai.Dtos.Common;

namespace Termorai.Dtos.Platform;

public class PlatformUserListInput : PagedListInput
{
    /// <summary>Text searched in the user name, e-mail, name and surname.</summary>
    public string? Filter { get; set; }
}
