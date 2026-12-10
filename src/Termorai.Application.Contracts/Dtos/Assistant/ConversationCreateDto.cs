using System;
using Termorai.Enums;

namespace Termorai.Dtos.Assistant;

/// <summary>Starts a thread about one document, one collection or the whole readable workspace with its first question.</summary>
public record ConversationCreateDto(
    ConversationScope Scope,
    Guid? DocumentId,
    Guid? CollectionId,
    string Question
);
