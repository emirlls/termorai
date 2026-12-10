using System.Collections.Generic;

namespace Termorai.AiServices.Models;

/// <param name="CitedLabels">Labels of the offered sources the answer cites; unknown labels are already removed.</param>
public sealed record AssistantAnswerResult(
    string? Answer,
    bool InsufficientEvidence,
    IReadOnlyList<string>? CitedLabels,
    string? Model,
    string? PromptVersion,
    AiServiceFailure? Failure
)
{
    public bool Succeeded => Failure is null;

    public static AssistantAnswerResult Success(
        string answer,
        bool insufficientEvidence,
        IReadOnlyList<string> citedLabels,
        string model,
        string promptVersion
    ) => new(answer, insufficientEvidence, citedLabels, model, promptVersion, null);

    public static AssistantAnswerResult Failed(AiServiceFailure failure) => new(null, false, null, null, null, failure);
}
