using System;

namespace Termorai.Dtos.Reviews;

public record ReviewCommentDto(
    Guid Id,
    Guid AuthorUserId,
    string Text,
    DateTime CreatedAt
);
