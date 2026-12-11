namespace Termorai.Enums;

public enum ObligationSource
{
    /// <summary>Computed from the extracted contract fields; follows them when they change.</summary>
    Derived = 0,

    /// <summary>Entered by a person.</summary>
    Manual = 1,

    /// <summary>Suggested by the AI from a clause and approved by a person; edited like a manual one.</summary>
    Proposal = 2
}
