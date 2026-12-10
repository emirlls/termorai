namespace Termorai.Enums;

/// <summary>Lifecycle of a contract document as the user sees it; derived from the processing run of its current version.</summary>
public enum DocumentStatus
{
    Uploaded = 1,
    Queued = 2,
    Extracting = 3,
    Indexing = 4,
    Analyzing = 5,
    Ready = 6,

    /// <summary>Searchable, but field extraction or risk evaluation did not finish; warnings say which.</summary>
    PartiallyReady = 7,
    Failed = 8,
    Archived = 9
}
