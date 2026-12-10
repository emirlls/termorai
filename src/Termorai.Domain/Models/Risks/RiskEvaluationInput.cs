using System;
using System.Collections.Generic;

namespace Termorai.Models.Risks;

/// <param name="FieldValues">Effective (human-corrected when available) values by field key.</param>
public sealed record RiskEvaluationInput(
    IReadOnlyDictionary<string, string?> FieldValues,
    IReadOnlyList<RiskTextPassage> Passages);
