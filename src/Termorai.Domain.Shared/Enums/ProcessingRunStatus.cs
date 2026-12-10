namespace Termorai.Enums;

public enum ProcessingRunStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,

    /// <summary>Indexed and searchable; an analysis stage failed for good.</summary>
    CompletedWithWarnings = 4,
    Failed = 5
}
