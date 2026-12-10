namespace Termorai.Enums;

/// <summary>State of an assistant answer, produced in the background queue.</summary>
public enum AnswerStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}
