using System.Collections.Generic;

namespace Termorai.Dtos.Assistant;

public record ConversationDetailDto(
    ConversationDto Conversation,
    IReadOnlyList<ConversationMessageDto> Messages
);
