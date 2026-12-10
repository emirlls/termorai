using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Comparisons;

/// <summary>Deterministic comparison of two versions: aligned sections, changed fields and changed findings.</summary>
public record VersionComparisonDto(
    Guid DocumentId,
    Guid BaseVersionId,
    Guid TargetVersionId,
    int BaseVersionNumber,
    int TargetVersionNumber,
    IReadOnlyList<SectionChangeDto> Changes,
    IReadOnlyList<FieldChangeDto> FieldChanges,
    IReadOnlyList<FindingChangeDto> FindingChanges
);
