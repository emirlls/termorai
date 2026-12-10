using Termorai.Constants;
using Termorai.Entities.Processing;
using Termorai.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NpgsqlTypes;
using Pgvector;

namespace Termorai.EntityFrameworkCore;

/// <summary>
/// PostgreSQL storage of the two retrieval indexes. The module maps the chunk vector provider-neutrally (bytes) and
/// has no full-text column; this host runs on PostgreSQL, so it stores the vector as pgvector <c>vector(1024)</c>
/// with an HNSW cosine index and adds a generated <c>tsvector</c> column with a GIN index for keyword search.
/// </summary>
public static class SearchStoreModelBuilderExtensions
{
    private static readonly ValueConverter<float[], Vector> ToPgvector = new(
        vector => new Vector(vector),
        vector => vector.ToArray()
    );

    /// <summary>Heading and text, so a match on a section title also finds its chunks.</summary>
    private static readonly string SearchVectorSql =
        $"to_tsvector('{DatabaseConstants.FullText.Configuration}'::regconfig, coalesce(section_heading, '') || ' ' || text)";

    public static void ConfigureTermoraiSearchStore(this ModelBuilder builder)
    {
        builder.HasPostgresExtension(DatabaseConstants.Vectors.Extension);

        builder.Entity<DocumentChunk>(entity =>
        {
            entity.Property(c => c.Embedding!)
                .HasConversion(ToPgvector, EmbeddingVectorConversions.Comparer)
                .HasColumnType($"{DatabaseConstants.Vectors.Extension}({EmbeddingConstants.Dimensions})");

            entity.HasIndex(c => c.Embedding)
                .HasDatabaseName(DatabaseConstants.Indexes.ChunkEmbedding)
                .HasMethod(DatabaseConstants.Vectors.IndexMethod)
                .HasOperators(DatabaseConstants.Vectors.CosineOperators);

            entity.Property<NpgsqlTsVector>(DatabaseConstants.FullText.SearchVectorProperty)
                .HasColumnName(DatabaseConstants.FullText.SearchVectorColumn)
                .HasComputedColumnSql(SearchVectorSql, stored: true);

            entity.HasIndex(DatabaseConstants.FullText.SearchVectorProperty)
                .HasDatabaseName(DatabaseConstants.Indexes.ChunkSearchVector)
                .HasMethod(DatabaseConstants.FullText.IndexMethod);
        });
    }
}
