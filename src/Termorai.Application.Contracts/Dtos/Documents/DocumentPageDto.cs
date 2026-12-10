namespace Termorai.Dtos.Documents;

/// <param name="PageNumber"><c>null</c> for formats without pages (DOCX): the whole text is one page.</param>
public record DocumentPageDto(
    int? PageNumber,
    string Text
);
