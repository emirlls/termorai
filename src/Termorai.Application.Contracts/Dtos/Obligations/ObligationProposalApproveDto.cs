using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// Turns a suggestion into an obligation as the reviewer confirms it. The date is <see cref="DueDate"/> for a fixed
/// date, the contract date <see cref="Anchor"/> moved by <see cref="OffsetValue"/>, or — for a deadline counted from
/// an event such as delivery — <see cref="EventDate"/> moved by <see cref="OffsetValue"/> (then
/// <see cref="Anchor"/> is <see cref="ObligationAnchor.FixedDate"/> and the obligation keeps the computed date).
/// </summary>
public record ObligationProposalApproveDto(
    string Title,
    string? Description,
    ObligationCategory Category,
    ObligationPriority Priority,
    ResponsibleParty ResponsibleParty,
    ObligationAnchor Anchor,
    DateOnly? DueDate,
    DateOnly? EventDate,
    int OffsetValue,
    ObligationOffsetUnit OffsetUnit,
    BusinessDayRule BusinessDayRule,
    ObligationRecurrence Recurrence,
    int ReminderDaysBefore,
    IReadOnlyList<Guid>? AssigneeUserIds
);
