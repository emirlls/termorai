using System;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>Title, due date and recurrence only apply to manual obligations; leave them empty for derived ones.</summary>
public record ObligationUpdateDto(
    string? Title,
    string? Description,
    DateOnly? DueDate,
    ObligationRecurrence? Recurrence,
    int ReminderDaysBefore
);
