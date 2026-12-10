using Termorai.Enums;

namespace Termorai.Dtos.Risks;

public record RiskFindingStatusUpdateDto(
    RiskFindingStatus Status,
    string? Comment
);
