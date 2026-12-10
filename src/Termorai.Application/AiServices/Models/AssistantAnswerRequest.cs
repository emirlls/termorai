using System.Collections.Generic;

namespace Termorai.AiServices.Models;

/// <param name="History">Earlier turns of the thread, oldest first; context only, never a source.</param>
public sealed record AssistantAnswerRequest(
    string Question,
    string? Language,
    IReadOnlyList<AssistantTurn> History,
    IReadOnlyList<AssistantSource> Sources
);
