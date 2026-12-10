using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Constants;
using Termorai.Models.Search;

namespace Termorai.Search;

/// <summary>
/// Fuses ranked lists by reciprocal rank (1 / (k + rank)); scores of different retrieval methods are not comparable,
/// their orders are.
/// </summary>
public static class ReciprocalRankFusion
{
    public static List<ChunkSearchHit> Fuse(int maxResultCount, params IReadOnlyList<ChunkSearchHit>[] rankings)
    {
        var scores = new Dictionary<Guid, double>();
        foreach (var ranking in rankings)
        {
            for (var rank = 0; rank < ranking.Count; rank++)
            {
                var id = ranking[rank].ChunkId;
                scores[id] = scores.GetValueOrDefault(id) + 1d / (SearchConstants.ReciprocalRankConstant + rank + 1);
            }
        }

        return scores
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .Take(Math.Max(0, maxResultCount))
            .Select(pair => new ChunkSearchHit(pair.Key, pair.Value))
            .ToList();
    }
}
