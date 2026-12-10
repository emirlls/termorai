using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Enums;
using Termorai.Models.Collections;
using Termorai.Models.Search;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Processing;
using Volo.Abp.DependencyInjection;

namespace Termorai.Search;

/// <summary>
/// Hybrid retrieval over the current versions of the documents inside an access scope: keyword and semantic
/// candidates fused by reciprocal rank. Both halves receive only authorized version ids, and the chunks returned are
/// checked once more against that list, so a candidate outside the scope can never reach the caller.
/// </summary>
public class HybridSearchService : ITransientDependency
{
    private static readonly DocumentStatus[] SearchableStatuses = [DocumentStatus.Analyzing, DocumentStatus.Ready, DocumentStatus.PartiallyReady];

    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly IChunkKeywordSearcher _chunkKeywordSearcher;
    private readonly IChunkVectorSearcher _chunkVectorSearcher;
    private readonly IEmbeddingProvider _embeddingProvider;
    private readonly AiUsageRecorder _aiUsageRecorder;

    public HybridSearchService(
        IContractDocumentRepository contractDocumentRepository,
        IDocumentChunkRepository documentChunkRepository,
        IChunkKeywordSearcher chunkKeywordSearcher,
        IChunkVectorSearcher chunkVectorSearcher,
        IEmbeddingProvider embeddingProvider,
        AiUsageRecorder aiUsageRecorder
    )
    {
        _contractDocumentRepository = contractDocumentRepository;
        _documentChunkRepository = documentChunkRepository;
        _chunkKeywordSearcher = chunkKeywordSearcher;
        _chunkVectorSearcher = chunkVectorSearcher;
        _embeddingProvider = embeddingProvider;
        _aiUsageRecorder = aiUsageRecorder;
    }

    /// <summary>Current versions of the indexed, non-archived documents inside the scope, optionally narrowed.</summary>
    public async Task<List<SearchableVersion>> GetSearchableVersionsAsync(
        CollectionAccessScope scope,
        Guid? collectionId,
        Guid? documentId,
        CancellationToken cancellationToken = default
    )
    {
        var effectiveScope = collectionId is { } id ? scope.Narrow(id) : scope;
        var documents = await _contractDocumentRepository.GetSearchableInScopeAsync(effectiveScope, SearchableStatuses, documentId, cancellationToken);
        return documents
            .Where(d => d.CurrentVersionId is not null)
            .Select(d => new SearchableVersion(d.Id, d.CurrentVersionId!.Value, d.CollectionId, d.Title, d.Language))
            .ToList();
    }

    public async Task<HybridSearchResult> SearchAsync(
        string query,
        SearchMode mode,
        IReadOnlyList<SearchableVersion> versions,
        int maxResultCount,
        Guid? tenantId,
        CancellationToken cancellationToken = default
    )
    {
        if (versions.Count == 0 || string.IsNullOrWhiteSpace(query))
        {
            return new HybridSearchResult([], mode == SearchMode.Keyword);
        }

        var byVersion = versions.ToDictionary(v => v.DocumentVersionId);
        var versionIds = byVersion.Keys.ToList();

        var keywordHits = mode == SearchMode.Semantic
            ? []
            : await _chunkKeywordSearcher.SearchAsync(query, versionIds, SearchConstants.CandidatePoolSize, cancellationToken);

        var semanticAvailable = mode == SearchMode.Keyword;
        List<ChunkSearchHit> vectorHits = [];
        if (mode != SearchMode.Keyword)
        {
            var vector = await EmbedQueryAsync(query, tenantId, cancellationToken);
            if (vector is not null)
            {
                semanticAvailable = true;
                vectorHits = await _chunkVectorSearcher.SearchAsync(
                    vector.Value.Vector, vector.Value.Model, vector.Value.InputVersion, versionIds, SearchConstants.CandidatePoolSize, cancellationToken);
            }
        }

        var fused = ReciprocalRankFusion.Fuse(maxResultCount, keywordHits, vectorHits);
        var chunks = (await _documentChunkRepository.GetListByIdsAsync(fused.Select(h => h.ChunkId).ToList(), cancellationToken))
            .ToDictionary(c => c.Id);

        var ranked = fused
            .Where(hit => chunks.TryGetValue(hit.ChunkId, out var chunk) && byVersion.ContainsKey(chunk.DocumentVersionId))
            .Select(hit => new RankedChunk(chunks[hit.ChunkId], byVersion[chunks[hit.ChunkId].DocumentVersionId], hit.Score))
            .ToList();
        return new HybridSearchResult(ranked, semanticAvailable);
    }

    private async Task<(float[] Vector, string Model, string InputVersion)?> EmbedQueryAsync(
        string query,
        Guid? tenantId,
        CancellationToken cancellationToken
    )
    {
        var stopwatch = AiUsageRecorder.Start();
        var text = query.Length <= EmbeddingConstants.MaxInputCharacters ? query : query[..EmbeddingConstants.MaxInputCharacters];
        var result = await _embeddingProvider.EmbedAsync(new EmbeddingRequest(EmbeddingConstants.QueryInputType, [text]), cancellationToken);
        await _aiUsageRecorder.RecordAsync(tenantId, AiOperation.Embedding, result.ModelName, result.Failure?.Code, stopwatch, 1, null, cancellationToken);
        return result.Succeeded ? (result.Vectors![0], result.ModelName!, result.InputVersion!) : null;
    }
}
