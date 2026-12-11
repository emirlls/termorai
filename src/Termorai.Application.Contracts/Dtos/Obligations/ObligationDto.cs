using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// A contract deadline. <see cref="Title"/> is empty for derived obligations; the client names them by
/// <see cref="Kind"/>. <see cref="DueDate"/> is <see cref="ScheduledDate"/> moved off weekends and holidays by
/// <see cref="BusinessDayRule"/>; <see cref="DaysLeft"/> is negative once it has passed. A relative obligation is
/// counted from the contract date <see cref="Anchor"/> by the signed <see cref="OffsetValue"/>. <see cref="DepartmentId"/>
/// is the department of the contract. <see cref="PendingChange"/> is what the contract fields call for and waits for
/// a person; until then the dates stay as they are.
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
    DateOnly ScheduledDate,
    DateOnly DueDate,
    int DaysLeft,
    bool IsOverdue,
    BusinessDayRule BusinessDayRule,
    ObligationAnchor Anchor,
    int OffsetValue,
    ObligationOffsetUnit OffsetUnit,
    ObligationRecurrence Recurrence,
    int ReminderDaysBefore,
    ObligationStatus Status,
    IReadOnlyList<Guid> AssigneeUserIds,
    IReadOnlyList<string> SourceFieldKeys,
    bool IsHumanVerified,
    Guid? CompletedByUserId,
    DateTime? CompletedAt,
    string? CompletionNote,
    DateTime CreationTime,
    Guid? DepartmentId,
    IReadOnlyList<ObligationEvidenceDto> Evidence,
    ObligationCategory Category,
    ObligationPriority Priority,
    ResponsibleParty ResponsibleParty,
    Guid? ProposalId,
    string? SourceExcerpt,
    string? SourceClauseNumber,
    int? SourcePageNumber,
    ObligationPendingChangeDto? PendingChange
);
