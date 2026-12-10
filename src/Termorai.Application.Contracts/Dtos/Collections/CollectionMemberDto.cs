using System;

namespace Termorai.Dtos.Collections;

public record CollectionMemberDto(
    Guid UserId,
    string? UserName,
    string? Email,
    string? FullName,
    DateTime AddedAt
);
