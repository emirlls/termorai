using System;
using Termorai.Enums;

namespace Termorai.Dtos.Reviews;

public record ReviewTaskDto(
    Guid Id,
    Guid DocumentId,
    Guid DocumentVersionId,
    Guid CollectionId,
    string? DocumentTitle,
    string Title,
    ReviewTaskStatus Status,
    Guid? AssigneeUserId,
    DateTime? DueDate,
    DateTime CreationTime,
    Guid? CreatorId
);
