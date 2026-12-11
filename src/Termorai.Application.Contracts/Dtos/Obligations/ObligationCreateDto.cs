using System;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>A manual obligation of a document, e.g. a monthly report the contract requires.</summary>
public record ObligationCreateDto(
    Guid DocumentId,
    string Title,
    string? Description,
    DateOnly DueDate,
    ObligationRecurrence Recurrence,
    int ReminderDaysBefore,
    Guid? AssigneeUserId
);
