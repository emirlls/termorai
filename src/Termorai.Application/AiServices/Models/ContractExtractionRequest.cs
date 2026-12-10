using System.Collections.Generic;

namespace Termorai.AiServices.Models;

/// <summary>The fields to extract (schema) and the numbered passages they may be taken from.</summary>
public sealed record ContractExtractionRequest(
    string SchemaVersion,
    string? Language,
    IReadOnlyList<FieldSchemaItem> Fields,
    IReadOnlyList<PassageItem> Passages
);
