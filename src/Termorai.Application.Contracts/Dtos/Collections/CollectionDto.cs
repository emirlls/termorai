using System;
using Termorai.Enums;

namespace Termorai.Dtos.Collections;

public record CollectionDto(
    Guid Id,
    string Name,
    string? Description,
    ContractCategory Category,
    CollectionKind Kind,
    CollectionVisibility Visibility,
    bool RequiresReview,
    bool IsArchived,
    DateTime CreationTime,
    int MemberCount
);
