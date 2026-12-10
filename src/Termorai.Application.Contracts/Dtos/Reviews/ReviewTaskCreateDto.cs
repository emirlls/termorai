using System;

namespace Termorai.Dtos.Reviews;

/// <summary>Creates a review of the document's current version.</summary>
public record ReviewTaskCreateDto(
    Guid DocumentId,
    string Title,
    Guid? AssigneeUserId,
    DateTime? DueDate
);
