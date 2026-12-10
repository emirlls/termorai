using System;

namespace Termorai.Dtos.Reviews;

public record ReviewTaskAssignDto(
    Guid? AssigneeUserId,
    DateTime? DueDate
);
