namespace Termorai.Enums;

/// <summary>Which waiting work the local model takes next once it is free.</summary>
public enum LocalModelPriority
{
    /// <summary>Short work a user is waiting for on screen (assistant answers, interview feedback, job requirements).</summary>
    Interactive = 0,

    /// <summary>Long analyses that finish in the background (resume parsing, candidate resumes).</summary>
    Background = 1
}
