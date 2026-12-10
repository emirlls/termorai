using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Assistant;
using Termorai.Entities.Conversations;
using Termorai.Enums;
using Termorai.Managers.Conversations;
using Termorai.Permissions.Assistant;
using Termorai.Profiles.Assistant;
using Termorai.Repositories.Conversations;
using Termorai.Repositories.Documents;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Termorai.Services.Assistant;

/// <summary>
/// Conversations belong to the user who started them. Answers are produced in the background; the client follows
/// them through live events and reads the conversation again.
/// </summary>
[Authorize(AssistantPermissions.Default)]
public class ConversationAppService : TermoraiAppService, IConversationAppService
{
    private const int MaxListSize = 50;

    private readonly IConversationRepository _conversationRepository;
    private readonly IConversationMessageRepository _conversationMessageRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly ConversationManager _conversationManager;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly ConversationMapper _conversationMapper;

    public ConversationAppService(
        IConversationRepository conversationRepository,
        IConversationMessageRepository conversationMessageRepository,
        IContractDocumentRepository contractDocumentRepository,
        ConversationManager conversationManager,
        CollectionAccessResolver collectionAccessResolver,
        ConversationMapper conversationMapper
    )
    {
        _conversationRepository = conversationRepository;
        _conversationMessageRepository = conversationMessageRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _conversationManager = conversationManager;
        _collectionAccessResolver = collectionAccessResolver;
        _conversationMapper = conversationMapper;
    }

    public async Task<ConversationDetailDto> CreateAsync(ConversationCreateDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        Guid? collectionId = null;
        Guid? documentId = null;
        string title;
        if (input.Scope == ConversationScope.Workspace)
        {
            // Membership is checked here; what is readable is resolved again for every question.
            await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
            title = input.Question;
        }
        else if (input.Scope == ConversationScope.Document)
        {
            var document = await _collectionAccessResolver.GetDocumentAsync(
                userId, input.DocumentId ?? throw new BusinessException(ExceptionCodes.Conversation.InvalidScope), cancellationToken);
            collectionId = document.CollectionId;
            documentId = document.Id;
            title = document.Title;
        }
        else
        {
            var collection = await _collectionAccessResolver.GetCollectionAsync(
                userId, input.CollectionId ?? throw new BusinessException(ExceptionCodes.Conversation.InvalidScope), cancellationToken: cancellationToken);
            collectionId = collection.Id;
            title = collection.Name;
        }

        var conversation = new Conversation(
            GuidGenerator.Create(), CurrentTenant.Id!.Value, userId, input.Scope, collectionId, documentId, Title(input.Question, title), Clock.Now);
        await _conversationRepository.InsertAsync(conversation, cancellationToken: cancellationToken);
        await _conversationManager.AskAsync(conversation, input.Question.Trim(), cancellationToken);
        return await ToDetailAsync(conversation, cancellationToken);
    }

    public async Task<List<ConversationDto>> GetListAsync(ConversationListInput input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        var conversations = await _conversationRepository.GetOwnedListAsync(userId, input.DocumentId, MaxListSize, cancellationToken);
        // A conversation about a collection the user can no longer read is hidden, not deleted.
        return conversations.Where(c => c.IsVisibleWithin(scope)).Select(_conversationMapper.ToDto).ToList();
    }

    public async Task<ConversationDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await ToDetailAsync(await GetOwnedAsync(id, cancellationToken), cancellationToken);
    }

    public async Task<ConversationDetailDto> AskAsync(Guid id, QuestionDto input, CancellationToken cancellationToken = default)
    {
        var conversation = await GetOwnedAsync(id, cancellationToken);
        await _conversationManager.AskAsync(conversation, input.Question.Trim(), cancellationToken);
        return await ToDetailAsync(conversation, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.FindOwnedAsync(id, CurrentUser.GetId(), cancellationToken)
                           ?? throw new BusinessException(ExceptionCodes.Conversation.NotFound);
        await _conversationMessageRepository.DeleteByConversationsAsync([conversation.Id], cancellationToken);
        await _conversationRepository.HardDeleteAsync(conversation, autoSave: true, cancellationToken);
    }

    /// <summary>Owned by the user and still inside their access scope.</summary>
    private async Task<Conversation> GetOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetId();
        var conversation = await _conversationRepository.FindOwnedAsync(id, userId, cancellationToken);
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        if (conversation is null || !conversation.IsVisibleWithin(scope))
        {
            throw new BusinessException(ExceptionCodes.Conversation.NotFound);
        }

        return conversation;
    }

    private async Task<ConversationDetailDto> ToDetailAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        var messages = await _conversationMessageRepository.GetListByConversationAsync(conversation.Id, cancellationToken);
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var citedIds = messages.SelectMany(m => m.Citations).Select(c => c.DocumentId).Distinct().ToList();
        var readable = await _contractDocumentRepository.GetIdsInScopeAsync(scope, citedIds, cancellationToken);
        var titles = (await _contractDocumentRepository.GetListAsync(d => readable.Contains(d.Id), cancellationToken: cancellationToken))
            .ToDictionary(d => d.Id, d => d.Title);
        return new ConversationDetailDto(
            _conversationMapper.ToDto(conversation),
            messages.OrderBy(m => m.CreationTime).Select(m => _conversationMapper.ToDto(m, titles)).ToList());
    }

    private static string Title(string question, string fallback)
    {
        var text = question.Trim();
        if (text.Length == 0)
        {
            return fallback;
        }

        return text.Length <= ConversationConstants.TitleMaxLength ? text : text[..(ConversationConstants.TitleMaxLength - 1)] + "…";
    }
}
