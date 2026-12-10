using System;
using Termorai.Enums;

namespace Termorai.Dtos.Reviews;

public record ReviewStateChangeDto(
    ReviewTaskStatus FromStatus,
    ReviewTaskStatus ToStatus,
    Guid ChangedByUserId,
    string? Note,
    DateTime ChangedAt
);
