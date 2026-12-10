using Termorai.Dtos.Common;

namespace Termorai.Dtos.Collections;

public class CollectionListInput : PagedListInput
{
    public string? Filter { get; set; }
    public bool IncludeArchived { get; set; }
}
