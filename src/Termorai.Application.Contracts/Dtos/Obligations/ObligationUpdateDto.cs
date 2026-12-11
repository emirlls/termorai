using System;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// Title, recurrence and schedule (<see cref="Anchor"/>, <see cref="DueDate"/>, offset) only apply to manual
/// obligations; leave them empty for derived ones. <see cref="BusinessDayRule"/> applies to both.
/// </summary>
public record ObligationUpdateDto(
    string? Title,
    string? Description,
    ObligationRecurrence? Recurrence,
    int ReminderDaysBefore,
    BusinessDayRule BusinessDayRule,
    ObligationAnchor? Anchor,
    DateOnly? DueDate,
    int? OffsetValue,
    ObligationOffsetUnit? OffsetUnit,
    ObligationCategory? Category = null,
    ObligationPriority? Priority = null,
    ResponsibleParty? ResponsibleParty = null
);
