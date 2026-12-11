using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// A manual obligation of a document, e.g. a monthly report the contract requires. Its date is <see cref="DueDate"/>
/// when <see cref="Anchor"/> is <see cref="ObligationAnchor.FixedDate"/>; otherwise the contract date moved by the
/// signed <see cref="OffsetValue"/> (negative is before it). A relative obligation does not recur.
/// </summary>
public record ObligationCreateDto(
    Guid DocumentId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    ObligationAnchor Anchor,
    int OffsetValue,
    ObligationOffsetUnit OffsetUnit,
    BusinessDayRule BusinessDayRule,
    ObligationRecurrence Recurrence,
    int ReminderDaysBefore,
    IReadOnlyList<Guid>? AssigneeUserIds,
    ObligationCategory Category = ObligationCategory.Other,
    ObligationPriority Priority = ObligationPriority.Medium,
    ResponsibleParty ResponsibleParty = ResponsibleParty.Unknown
);
