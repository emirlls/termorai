using System;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// What the contract fields call for and a person has not decided yet. <see cref="ScheduledDate"/> is the new date
/// of a reschedule, before the obligation's business-day rule moves it.
/// </summary>
public record ObligationPendingChangeDto(ObligationChangeKind Kind, DateOnly? ScheduledDate, DateTime DetectedAt);
