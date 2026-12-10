using System.Collections.Generic;

namespace Termorai.Models.Risks;

/// <param name="MessageArguments">Values of the placeholders in the localized finding message.</param>
public sealed record RiskRuleMatch(
    string? AffectedFieldKey,
    IReadOnlyDictionary<string, string> MessageArguments,
    IReadOnlyList<RiskEvidence> Evidence);
