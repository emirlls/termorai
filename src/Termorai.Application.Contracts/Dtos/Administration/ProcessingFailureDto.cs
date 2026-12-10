using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Administration;

public record ProcessingFailureDto(
    Guid RunId,
    Guid DocumentId,
    Guid DocumentVersionId,
    Guid CorrelationId,
    ProcessingStage Stage,
    ProcessingRunStatus Status,
    string? FailureCode,
    IReadOnlyList<string> Warnings,
    DateTime? CompletedAt
);
