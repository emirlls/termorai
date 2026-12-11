namespace Termorai.Enums;

/// <summary>What a finished piece of background work was; the client picks the page and the text by it.</summary>
public enum LiveEventKind
{
    DocumentProcessing = 0,
    AssistantAnswer = 1,

    /// <summary>An obligation of a document the user owns or is assigned to is due soon.</summary>
    ObligationDue = 2,

    /// <summary>An obligation of a document the user owns or is assigned to passed its due date.</summary>
    ObligationOverdue = 3,

    /// <summary>The AI suggested obligations from a document the user uploaded; they wait for review.</summary>
    ObligationSuggestions = 4
}
