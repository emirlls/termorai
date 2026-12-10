using System;

namespace Termorai.Models.Risks;

/// <summary>What a finding is based on: an extracted field, a text excerpt, or both, with where it is.</summary>
public sealed record RiskEvidence(string? FieldKey, string? Value, string? Excerpt, int? PageNumber, Guid? ChunkId);
