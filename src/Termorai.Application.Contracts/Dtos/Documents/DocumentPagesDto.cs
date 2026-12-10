using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Documents;

public record DocumentPagesDto(
    Guid DocumentVersionId,
    int VersionNumber,
    IReadOnlyList<DocumentPageDto> Pages
);
