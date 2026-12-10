using Termorai.Enums;

namespace Termorai.Dtos.Administration;

public record AiUsageOperationDto(
    AiOperation Operation,
    int Calls,
    int Failures,
    double AverageDurationMilliseconds,
    long MaxDurationMilliseconds
);
