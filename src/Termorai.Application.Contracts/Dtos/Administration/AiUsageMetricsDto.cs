using System.Collections.Generic;

namespace Termorai.Dtos.Administration;

public record AiUsageMetricsDto(
    int Days,
    IReadOnlyList<AiUsageOperationDto> Operations
);
