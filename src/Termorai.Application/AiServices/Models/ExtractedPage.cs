namespace Termorai.AiServices.Models;

/// <param name="PageNumber">1-based PDF page; <c>null</c> for formats without pages.</param>
public sealed record ExtractedPage(int? PageNumber, string Text);
