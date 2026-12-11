namespace Termorai.Enums;

/// <summary>What a change of the contract fields would do to an obligation computed from them.</summary>
public enum ObligationChangeKind
{
    /// <summary>The fields give another date.</summary>
    Reschedule = 0,

    /// <summary>The fields no longer give this deadline.</summary>
    Remove = 1
}
