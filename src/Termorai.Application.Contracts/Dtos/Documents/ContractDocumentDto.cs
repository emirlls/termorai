using System;
using Termorai.Enums;

namespace Termorai.Dtos.Documents;

public record ContractDocumentDto(
    Guid Id,
    Guid CollectionId,
    string Title,
    DocumentStatus Status,
    Guid? CurrentVersionId,
    int VersionCount,
    string? Language,
    Guid OwnerUserId,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    DateTime? ArchivedAt,
    Guid? DepartmentId
);
