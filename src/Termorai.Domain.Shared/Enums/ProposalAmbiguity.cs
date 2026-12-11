using System;

namespace Termorai.Enums;

/// <summary>What a reviewer should check before approving an AI suggestion.</summary>
[Flags]
public enum ProposalAmbiguity
{
    None = 0,

    /// <summary>The clause names no date or period.</summary>
    NoDate = 1,

    /// <summary>The date is counted from an event (delivery, acceptance) whose date is not known yet.</summary>
    UnresolvedReference = 2,

    /// <summary>The deadline is in hours; obligations are tracked by date.</summary>
    HoursDeadline = 4,

    /// <summary>The model's quote matched the contract only loosely; the sentence shown is the contract's own.</summary>
    LooseQuote = 8,

    /// <summary>The clause does not clearly say which party must act.</summary>
    PartyUnclear = 16
}
