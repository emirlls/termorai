using Termorai.Enums;

namespace Termorai.Dtos.Reviews;

public record ReviewTaskTransitionDto(
    ReviewTaskStatus Status,
    string? Note
);
