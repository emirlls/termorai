using System;
using Termorai.Enums;

namespace Termorai.Dtos.Assistant;

public record ConversationDto(
    Guid Id,
    ConversationScope Scope,
    Guid? CollectionId,
    Guid? DocumentId,
    string Title,
    int MessageCount,
    DateTime LastMessageAt
);
