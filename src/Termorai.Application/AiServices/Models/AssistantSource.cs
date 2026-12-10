namespace Termorai.AiServices.Models;

/// <summary>A retrieved passage offered to the model; the model may cite it only by <see cref="Label"/>.</summary>
public sealed record AssistantSource(string Label, string DocumentTitle, int? PageNumber, string? SectionHeading, string Text);
