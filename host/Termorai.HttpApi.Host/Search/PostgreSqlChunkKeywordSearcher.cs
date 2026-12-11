using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.EntityFrameworkCore;
using Termorai.Models.Search;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Termorai.Search;

/// <summary>
/// Keyword search with PostgreSQL full text: chunks matching any term of the question (by word beginning, see
/// <see cref="KeywordQuery"/>) over the generated <c>search_vector</c> column (GIN index), ranked by <c>ts_rank_cd</c>,
/// so chunks matching more terms come first. Runs only inside the current workspace and over the authorized versions the caller passes in.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IChunkKeywordSearcher))]
public class PostgreSqlChunkKeywordSearcher : IChunkKeywordSearcher, ITransientDependency
{
    private static readonly string Sql = $"""
        SELECT c.id AS "ChunkId", ts_rank_cd(c.{DatabaseConstants.FullText.SearchVectorColumn}, q.query)::double precision AS "Score"
        FROM {DatabaseConstants.SchemaName}.{DatabaseConstants.Tables.DocumentChunks} c,
             to_tsquery('{DatabaseConstants.FullText.Configuration}'::regconfig, @query) AS q(query)
        WHERE c.tenant_id = @tenantId
          AND c.document_version_id = ANY(@versionIds)
          AND c.{DatabaseConstants.FullText.SearchVectorColumn} @@ q.query
        ORDER BY "Score" DESC, c.id
        LIMIT @limit
        """;

    private readonly IDbContextProvider<ITermoraiDbContext> _dbContextProvider;
    private readonly ICurrentTenant _currentTenant;

    public PostgreSqlChunkKeywordSearcher(IDbContextProvider<ITermoraiDbContext> dbContextProvider, ICurrentTenant currentTenant)
    {
        _dbContextProvider = dbContextProvider;
        _currentTenant = currentTenant;
    }

    public async Task<List<ChunkSearchHit>> SearchAsync(
        string query,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        var tsQuery = KeywordQuery.ToTsQuery(query);
        if (documentVersionIds.Count == 0 || tsQuery is null || _currentTenant.Id is not { } tenantId)
        {
            return [];
        }

        var dbContext = await _dbContextProvider.GetDbContextAsync();
        return await dbContext.Database
            .SqlQueryRaw<ChunkSearchHit>(
                Sql,
                new NpgsqlParameter("query", tsQuery),
                new NpgsqlParameter("tenantId", tenantId),
                new NpgsqlParameter("versionIds", documentVersionIds.ToArray()),
                new NpgsqlParameter("limit", maxResultCount))
            .ToListAsync(cancellationToken);
    }
}
