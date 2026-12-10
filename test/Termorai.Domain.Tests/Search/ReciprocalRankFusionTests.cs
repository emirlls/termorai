using System;
using Termorai.Models.Search;
using Shouldly;
using Xunit;

namespace Termorai.Search;

public class ReciprocalRankFusionTests
{
    [Fact]
    public void A_chunk_found_by_both_halves_ranks_above_chunks_found_by_one()
    {
        var both = Guid.NewGuid();
        var keywordOnly = Guid.NewGuid();
        var semanticOnly = Guid.NewGuid();

        var fused = ReciprocalRankFusion.Fuse(
            10,
            [new ChunkSearchHit(keywordOnly, 9), new ChunkSearchHit(both, 5)],
            [new ChunkSearchHit(semanticOnly, 0.9), new ChunkSearchHit(both, 0.8)]);

        fused[0].ChunkId.ShouldBe(both);
        fused.Count.ShouldBe(3);
    }

    [Fact]
    public void The_result_is_cut_to_the_requested_size()
    {
        var fused = ReciprocalRankFusion.Fuse(1, [new ChunkSearchHit(Guid.NewGuid(), 1), new ChunkSearchHit(Guid.NewGuid(), 0.5)]);

        fused.Count.ShouldBe(1);
    }
}
