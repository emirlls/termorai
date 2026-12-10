using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Dtos.Assistant;
using Termorai.Entities.Conversations;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Assistant;

public class ConversationMapper : ITransientDependency
{
    public ConversationDto ToDto(Conversation conversation)
    {
        return new ConversationDto(
            conversation.Id,
            conversation.Scope,
            conversation.CollectionId,
            conversation.DocumentId,
            conversation.Title,
            conversation.MessageCount,
            conversation.LastMessageAt
        );
    }

    /// <param name="readableDocuments">
    /// Titles of the documents the user may still read. An answer citing any other document is withheld as a whole: its
    /// text was written from that document, so hiding only the citation would still show the content.
    /// </param>
    public ConversationMessageDto ToDto(ConversationMessage message, IReadOnlyDictionary<Guid, string> readableDocuments)
    {
        if (!message.CitesOnly(readableDocuments.Keys.ToHashSet()))
        {
            return new ConversationMessageDto(
                message.Id, message.Role, string.Empty, message.Status, message.InsufficientEvidence, true, message.FailureCode,
                message.Model, message.PromptVersion, message.CreationTime, []);
        }

        return new ConversationMessageDto(
            message.Id,
            message.Role,
            message.Content,
            message.Status,
            message.InsufficientEvidence,
            false,
            message.FailureCode,
            message.Model,
            message.PromptVersion,
            message.CreationTime,
            message.Citations
                .Where(c => readableDocuments.ContainsKey(c.DocumentId))
                .OrderBy(c => c.SortOrder)
                .Select(c => new CitationDto(
                    c.Label, c.ChunkId, c.DocumentId, c.DocumentVersionId, readableDocuments[c.DocumentId], c.PageNumber, c.SectionHeading, c.Quote))
                .ToList()
        );
    }
}
