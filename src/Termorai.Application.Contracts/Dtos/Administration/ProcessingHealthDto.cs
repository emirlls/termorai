using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Administration;

public record ProcessingHealthDto(
    IReadOnlyDictionary<ProcessingRunStatus, int> Counts,
    IReadOnlyList<ProcessingFailureDto> RecentFailures
);
