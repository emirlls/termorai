using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Conversations;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Conversations;

public class EfCoreConversationRepository
    : EfCoreRepository<ITermoraiDbContext, Conversation, Guid>, IConversationRepository
{
    public EfCoreConversationRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Conversation?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Conversation>> GetOwnedListAsync(
        Guid userId,
        Guid? documentId,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .Where(c => c.UserId == userId && (documentId == null || c.DocumentId == documentId))
            .OrderByDescending(c => c.LastMessageAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Conversation>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => c.DocumentId == documentId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
