namespace Termorai.Enums;

public enum ConversationScope
{
    Document = 1,
    Collection = 2,

    /// <summary>Every document the asking user may read in the workspace, resolved again for each question.</summary>
    Workspace = 3
}
