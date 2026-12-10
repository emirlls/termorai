using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Conversations;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Conversations;

public interface IConversationRepository : IRepository<Conversation, Guid>
{
    Task<Conversation?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The user's threads, latest activity first; optionally those of one document.</summary>
    Task<List<Conversation>> GetOwnedListAsync(Guid userId, Guid? documentId, int maxResultCount, CancellationToken cancellationToken = default);

    Task<List<Conversation>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
