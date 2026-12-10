using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Extraction;

public record DocumentExtractionDto(
    Guid DocumentId,
    Guid DocumentVersionId,
    int VersionNumber,
    string SchemaVersion,
    IReadOnlyList<ExtractedFieldDto> Fields,
    IReadOnlyList<ExtractedClauseDto> Clauses
);
