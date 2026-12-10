using System;
using Termorai.Enums;

namespace Termorai.Dtos.Processing;

public record ProcessingStageAttemptDto(
    ProcessingStage Stage,
    int Attempt,
    DateTime StartedAt,
    DateTime? FinishedAt,
    bool? Succeeded,
    string? FailureCode
);
