using System.Collections.Generic;

namespace Termorai.Models.Risks;

/// <param name="ThresholdDays">Day limit of rules that compare a duration (notice period, payment term).</param>
/// <param name="ExtraKeywords">Workspace-specific phrases matched in addition to the built-in Turkish and English ones.</param>
public sealed record RiskRuleParameters(int? ThresholdDays = null, IReadOnlyList<string>? ExtraKeywords = null);
