using System.Collections.Generic;
using Termorai.Dtos.Processing;

namespace Termorai.Dtos.Documents;

public record ContractDocumentDetailDto(
    ContractDocumentDto Document,
    IReadOnlyList<DocumentVersionDto> Versions,
    ProcessingRunDto? CurrentProcessing
);
