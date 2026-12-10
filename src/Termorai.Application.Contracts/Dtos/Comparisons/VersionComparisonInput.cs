using System;

namespace Termorai.Dtos.Comparisons;

public class VersionComparisonInput
{
    public Guid BaseVersionId { get; set; }
    public Guid TargetVersionId { get; set; }
    public bool IncludeUnchanged { get; set; }
}
