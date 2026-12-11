using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>A reviewer's corrections to a suggestion before it is decided.</summary>
public record ObligationProposalUpdateDto(
    string Title,
    string? Description,
    ObligationCategory Category,
    ObligationPriority Priority,
    ResponsibleParty ResponsibleParty,
    ObligationRecurrence Recurrence
);
