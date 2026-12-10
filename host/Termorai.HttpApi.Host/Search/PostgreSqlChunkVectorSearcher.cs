using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Semantic search with pgvector: cosine distance (<c>&lt;=&gt;</c>) to the query vector, among the chunks embedded by
/// the same model and input version. Runs only inside the current workspace and over the authorized versions the caller passes in.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IChunkVectorSearcher))]
public class PostgreSqlChunkVectorSearcher : IChunkVectorSearcher, ITransientDependency
{
    private static readonly string Sql = $"""
        SELECT c.id AS "ChunkId", (1 - (c.embedding <=> CAST(@vector AS vector)))::double precision AS "Score"
        FROM {DatabaseConstants.SchemaName}.{DatabaseConstants.Tables.DocumentChunks} c
        WHERE c.tenant_id = @tenantId
          AND c.document_version_id = ANY(@versionIds)
          AND c.embedding IS NOT NULL
          AND c.embedding_model = @model
          AND c.embedding_input_version = @inputVersion
        ORDER BY c.embedding <=> CAST(@vector AS vector), c.id
        LIMIT @limit
        """;

    private readonly IDbContextProvider<ITermoraiDbContext> _dbContextProvider;
    private readonly ICurrentTenant _currentTenant;

    public PostgreSqlChunkVectorSearcher(IDbContextProvider<ITermoraiDbContext> dbContextProvider, ICurrentTenant currentTenant)
    {
        _dbContextProvider = dbContextProvider;
        _currentTenant = currentTenant;
    }

    public async Task<List<ChunkSearchHit>> SearchAsync(
        float[] queryVector,
        string embeddingModel,
        string inputVersion,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        if (documentVersionIds.Count == 0 || queryVector.Length != EmbeddingConstants.Dimensions || _currentTenant.Id is not { } tenantId)
        {
            return [];
        }

        var dbContext = await _dbContextProvider.GetDbContextAsync();
        return await dbContext.Database
            .SqlQueryRaw<ChunkSearchHit>(
                Sql,
                new NpgsqlParameter("vector", ToVectorLiteral(queryVector)),
                new NpgsqlParameter("tenantId", tenantId),
                new NpgsqlParameter("versionIds", documentVersionIds.ToArray()),
                new NpgsqlParameter("model", embeddingModel),
                new NpgsqlParameter("inputVersion", inputVersion),
                new NpgsqlParameter("limit", maxResultCount))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// pgvector's text form (<c>[0.1,0.2,...]</c>), cast in SQL: it does not depend on the vector type being
    /// registered with the connection's data source.
    /// </summary>
    private static string ToVectorLiteral(float[] vector) =>
        "[" + string.Join(',', vector.Select(value => value.ToString("R", CultureInfo.InvariantCulture))) + "]";
}
