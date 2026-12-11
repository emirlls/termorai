using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// A contract deadline. <see cref="Title"/> is empty for derived obligations; the client names them by
/// <see cref="Kind"/>. <see cref="DaysLeft"/> is negative once the due date has passed. <see cref="DepartmentId"/> is the
/// department of the contract.
/// </summary>
public record ObligationDto(
    Guid Id,
    Guid DocumentId,
    string? DocumentTitle,
    Guid? DocumentVersionId,
    ObligationKind Kind,
    ObligationSource Source,
    string? Title,
    string? Description,
    DateOnly DueDate,
    int DaysLeft,
    bool IsOverdue,
    ObligationRecurrence Recurrence,
    int ReminderDaysBefore,
    ObligationStatus Status,
    Guid? AssigneeUserId,
    IReadOnlyList<string> SourceFieldKeys,
    bool IsHumanVerified,
    Guid? CompletedByUserId,
    DateTime? CompletedAt,
    string? CompletionNote,
    DateTime CreationTime,
    Guid? DepartmentId
);
