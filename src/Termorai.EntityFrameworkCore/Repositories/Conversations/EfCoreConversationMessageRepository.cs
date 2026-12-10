using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Conversations;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Termorai.Repositories.Conversations;

public class EfCoreConversationMessageRepository
    : EfCoreRepository<ITermoraiDbContext, ConversationMessage, Guid>, IConversationMessageRepository
{
    public EfCoreConversationMessageRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<ConversationMessage>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public async Task<List<ConversationMessage>> GetListByConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .IncludeDetails()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreationTime)
            .ThenBy(m => m.Role)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> HasUnfinishedAnswerAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .AnyAsync(
                m => m.ConversationId == conversationId && (m.Status == AnswerStatus.Pending || m.Status == AnswerStatus.Processing),
                GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetDueIdsAcrossTenantsAsync(
        DateTime now,
        DateTime staleBefore,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(m => m.Role == MessageRole.Assistant
                            && ((m.Status == AnswerStatus.Pending && m.NextAttemptAt <= now)
                                || (m.Status == AnswerStatus.Processing && m.StartedAt <= staleBefore)))
                .OrderBy(m => m.NextAttemptAt)
                .Select(m => m.Id)
                .Take(maxResultCount)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task DeleteByConversationsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
    {
        var messages = await (await GetQueryableAsync())
            .IncludeDetails()
            .Where(m => conversationIds.Contains(m.ConversationId))
            .ToListAsync(GetCancellationToken(cancellationToken));
        await DeleteManyAsync(messages, autoSave: true, GetCancellationToken(cancellationToken));
    }
}
