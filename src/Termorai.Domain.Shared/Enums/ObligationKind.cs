namespace Termorai.Enums;

/// <summary>What an obligation is about. Everything but <see cref="Custom"/> is derived from the contract fields.</summary>
public enum ObligationKind
{
    Custom = 0,

    /// <summary>The contract term ends (<c>EndDate</c>): decide to renew, renegotiate or let it end.</summary>
    ContractExpiry = 1,

    /// <summary>Last day to give notice so an automatically renewing contract does not renew (<c>EndDate</c> − <c>NoticePeriodDays</c>).</summary>
    RenewalNoticeDeadline = 2
}
