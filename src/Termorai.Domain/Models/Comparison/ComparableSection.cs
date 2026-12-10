namespace Termorai.Models.Comparison;

/// <summary>A section of one version: its heading (or none), its text and the first page it is on.</summary>
public sealed record ComparableSection(string? Heading, string Text, int? PageNumber);
