using System;
using Termorai.Enums;

namespace Termorai.Dtos.Audit;

public record AuditEntryDto(
    Guid Id,
    Guid ActorUserId,
    string? ActorUserName,
    AuditAction Action,
    Guid? CollectionId,
    Guid? DocumentId,
    Guid? TargetId,
    string? Details,
    DateTime OccurredAt
);
