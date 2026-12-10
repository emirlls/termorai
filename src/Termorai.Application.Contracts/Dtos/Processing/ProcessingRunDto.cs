using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Processing;

/// <summary>The ingestion pipeline of one version: current stage, attempts and the model and parser versions used.</summary>
/// <param name="IndexOnly">A general document: text and indexing only, no contract fields or risk findings.</param>
public record ProcessingRunDto(
    Guid Id,
    Guid DocumentVersionId,
    Guid CorrelationId,
    string PipelineVersion,
    ProcessingStage Stage,
    bool IndexOnly,
    ProcessingRunStatus Status,
    int AttemptCount,
    DateTime NextAttemptAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    string? FailureCode,
    IReadOnlyList<string> Warnings,
    string? ParserVersion,
    string? EmbeddingModel,
    string? ExtractionModel,
    string? ExtractionPromptVersion,
    string? ExtractionSchemaVersion,
    IReadOnlyList<ProcessingStageAttemptDto> Attempts
);
