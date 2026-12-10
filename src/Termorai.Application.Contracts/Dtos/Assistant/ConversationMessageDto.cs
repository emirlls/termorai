using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Assistant;

/// <param name="InsufficientEvidence">The documents did not support an answer; the assistant says so instead of guessing.</param>
/// <param name="ContentWithheld">The answer cites a document the user can no longer read: its text and citations are left out.</param>
public record ConversationMessageDto(
    Guid Id,
    MessageRole Role,
    string Content,
    AnswerStatus Status,
    bool InsufficientEvidence,
    bool ContentWithheld,
    string? FailureCode,
    string? Model,
    string? PromptVersion,
    DateTime CreationTime,
    IReadOnlyList<CitationDto> Citations
);
