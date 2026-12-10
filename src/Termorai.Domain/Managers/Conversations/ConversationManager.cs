using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Conversations;
using Termorai.Repositories.Conversations;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Conversations;

/// <summary>Adds a question and its pending answer to a thread in one transaction; one unanswered question at a time.</summary>
public class ConversationManager : DomainService
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IConversationMessageRepository _conversationMessageRepository;

    public ConversationManager(IConversationRepository conversationRepository, IConversationMessageRepository conversationMessageRepository)
    {
        _conversationRepository = conversationRepository;
        _conversationMessageRepository = conversationMessageRepository;
    }

    public async Task<(ConversationMessage Question, ConversationMessage Answer)> AskAsync(
        Conversation conversation,
        string question,
        CancellationToken cancellationToken = default
    )
    {
        if (await _conversationMessageRepository.HasUnfinishedAnswerAsync(conversation.Id, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Conversation.AnswerPending);
        }

        var now = Clock.Now;
        conversation.RecordTurn(now);
        var tenantId = conversation.TenantId!.Value;
        var questionMessage = ConversationMessage.CreateQuestion(GuidGenerator.Create(), tenantId, conversation.Id, conversation.UserId, question, now);
        var answer = ConversationMessage.CreatePendingAnswer(
            GuidGenerator.Create(), tenantId, conversation.Id, conversation.UserId, questionMessage.Id, now.AddTicks(1));

        await _conversationMessageRepository.InsertAsync(questionMessage, cancellationToken: cancellationToken);
        await _conversationMessageRepository.InsertAsync(answer, cancellationToken: cancellationToken);
        await _conversationRepository.UpdateAsync(conversation, autoSave: true, cancellationToken);
        return (questionMessage, answer);
    }
}
