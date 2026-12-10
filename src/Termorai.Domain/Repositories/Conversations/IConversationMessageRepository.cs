using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Conversations;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Conversations;

public interface IConversationMessageRepository : IRepository<ConversationMessage, Guid>
{
    /// <summary>Messages of a thread in order, with citations.</summary>
    Task<List<ConversationMessage>> GetListByConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    Task<bool> HasUnfinishedAnswerAsync(Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>Ids of the answers due now or stuck in processing, across tenants, oldest first.</summary>
    Task<List<Guid>> GetDueIdsAcrossTenantsAsync(DateTime now, DateTime staleBefore, int maxResultCount, CancellationToken cancellationToken = default);

    Task DeleteByConversationsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);
}
