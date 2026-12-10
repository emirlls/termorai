namespace Termorai.Enums;

/// <summary>How a section changed between two versions of a contract.</summary>
public enum ChangeType
{
    Unchanged = 0,
    Added = 1,
    Removed = 2,
    Modified = 3
}
