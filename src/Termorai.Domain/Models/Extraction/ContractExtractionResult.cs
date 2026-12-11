using System.Collections.Generic;

namespace Termorai.Models.Extraction;

public sealed record ContractExtractionResult(
    string Model,
    string PromptVersion,
    string SchemaVersion,
    bool Truncated,
    IReadOnlyList<FieldExtractionValue> Fields,
    IReadOnlyList<ClauseExtractionValue> Clauses,
    IReadOnlyList<ObligationSuggestionValue>? Obligations = null,
    bool ObligationsFailed = false);
