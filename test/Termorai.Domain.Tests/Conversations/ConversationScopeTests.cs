using System;
using Termorai.Constants;
using Termorai.Entities.Conversations;
using Termorai.Enums;
using Termorai.Models.Collections;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Conversations;

public class ConversationScopeTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Conversation New(ConversationScope scope, Guid? collectionId, Guid? documentId) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), scope, collectionId, documentId, "Soru", Now);

    [Fact]
    public void A_workspace_thread_has_neither_collection_nor_document()
    {
        New(ConversationScope.Workspace, null, null).CollectionId.ShouldBeNull();
        Should.Throw<BusinessException>(() => New(ConversationScope.Workspace, Guid.NewGuid(), null))
            .Code.ShouldBe(ExceptionCodes.Conversation.InvalidScope);
        Should.Throw<BusinessException>(() => New(ConversationScope.Collection, null, null))
            .Code.ShouldBe(ExceptionCodes.Conversation.InvalidScope);
        Should.Throw<BusinessException>(() => New(ConversationScope.Document, Guid.NewGuid(), null))
            .Code.ShouldBe(ExceptionCodes.Conversation.InvalidScope);
    }

    [Fact]
    public void A_collection_thread_is_visible_only_while_its_collection_is_readable()
    {
        var collectionId = Guid.NewGuid();
        var thread = New(ConversationScope.Collection, collectionId, null);

        thread.IsVisibleWithin(CollectionAccessScope.Limited([collectionId])).ShouldBeTrue();
        thread.IsVisibleWithin(CollectionAccessScope.Limited([])).ShouldBeFalse();
        New(ConversationScope.Workspace, null, null).IsVisibleWithin(CollectionAccessScope.Limited([])).ShouldBeTrue();
    }
}
