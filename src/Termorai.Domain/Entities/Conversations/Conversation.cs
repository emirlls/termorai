using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Models.Collections;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Conversations;

/// <summary>
/// A user's question thread about one document, one collection or everything the user may read in the workspace.
/// Private to the user; the scope is re-checked against the user's current access on every question, so losing access
/// to the collection ends the thread too, and a workspace thread only ever searches what the user may read now.
/// </summary>
public class Conversation : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public ConversationScope Scope { get; private set; }
    public Guid? DocumentId { get; private set; }
    /// <summary>The collection of a document or collection thread; <c>null</c> for a workspace thread.</summary>
    public Guid? CollectionId { get; private set; }
    public string Title { get; private set; } = default!;
    public int MessageCount { get; private set; }
    public DateTime LastMessageAt { get; private set; }

    protected Conversation()
    {
    }

    public Conversation(
        Guid id,
        Guid tenantId,
        Guid userId,
        ConversationScope scope,
        Guid? collectionId,
        Guid? documentId,
        string title,
        DateTime now
    ) : base(id)
    {
        var valid = scope switch
        {
            ConversationScope.Document => documentId is not null && collectionId is not null,
            ConversationScope.Collection => documentId is null && collectionId is not null,
            ConversationScope.Workspace => documentId is null && collectionId is null,
            _ => false
        };
        if (!valid || collectionId == Guid.Empty || documentId == Guid.Empty)
        {
            throw new BusinessException(ExceptionCodes.Conversation.InvalidScope);
        }

        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        CollectionId = collectionId;
        Scope = scope;
        DocumentId = documentId;
        Title = Truncate(Check.NotNullOrWhiteSpace(title, nameof(title)).Trim(), ConversationConstants.TitleMaxLength);
        LastMessageAt = now;
    }

    /// <summary>Counts a question and its answer; refuses once the thread is full.</summary>
    internal void RecordTurn(DateTime now)
    {
        if (MessageCount + 2 > ConversationConstants.MaxMessagesPerConversation)
        {
            throw new BusinessException(ExceptionCodes.Conversation.MessageLimitReached);
        }

        MessageCount += 2;
        LastMessageAt = now;
    }

    /// <summary>Whether the user may still open the thread: a workspace thread always, others while their collection is readable.</summary>
    public bool IsVisibleWithin(CollectionAccessScope scope) =>
        CollectionId is not { } collectionId || scope.Allows(collectionId);

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
