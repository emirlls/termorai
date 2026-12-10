namespace Termorai.AiServices.Models;

/// <param name="Index">The chunk index the model cites as evidence.</param>
public sealed record PassageItem(int Index, int? PageNumber, string? SectionHeading, string Text);
