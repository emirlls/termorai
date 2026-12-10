using System;

namespace Termorai.Dtos.Dashboard;

/// <param name="IsHumanVerified">False when the date is an unreviewed model extraction.</param>
public record UpcomingContractDto(
    Guid DocumentId,
    string Title,
    Guid CollectionId,
    string FieldKey,
    DateOnly Date,
    int DaysLeft,
    bool IsHumanVerified
);
