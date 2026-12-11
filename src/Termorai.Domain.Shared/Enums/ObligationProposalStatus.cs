namespace Termorai.Enums;

/// <summary>Where an AI-suggested obligation stands; only a person's approval turns it into an obligation.</summary>
public enum ObligationProposalStatus
{
    Pending = 0,

    /// <summary>A reviewer flagged it for a closer look (legal review, unclear date or party).</summary>
    NeedsReview = 1,

    /// <summary>A person approved it; the obligation it became is linked.</summary>
    Approved = 2,

    Rejected = 3,

    /// <summary>A newer version of the contract was read before anybody decided.</summary>
    Superseded = 4
}
