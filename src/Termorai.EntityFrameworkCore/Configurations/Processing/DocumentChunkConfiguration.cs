using Termorai.Constants;
using Termorai.Entities.Processing;
using Termorai.Entities.Documents;
using Termorai.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Processing;

public class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.DocumentChunks, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Text).IsRequired().HasMaxLength(ChunkConstants.TextMaxLength);
        builder.Property(c => c.SectionHeading).HasMaxLength(ChunkConstants.SectionHeadingMaxLength);
        builder.Property(c => c.Language).HasMaxLength(ContractDocumentConstants.LanguageMaxLength);
        builder.Property(c => c.ContentHash).IsRequired().HasMaxLength(ChunkConstants.ContentHashLength).IsFixedLength();
        builder.Property(c => c.IndexVersion).IsRequired().HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(c => c.EmbeddingModel).HasMaxLength(EmbeddingConstants.ModelNameMaxLength);
        builder.Property(c => c.EmbeddingInputVersion).HasMaxLength(EmbeddingConstants.InputVersionMaxLength);
        builder.Property(c => c.Embedding!).HasConversion(EmbeddingVectorConversions.ToBytes, EmbeddingVectorConversions.Comparer);
        builder.Ignore(c => c.IsEmbedded);

        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(c => c.DocumentVersionId).OnDelete(DeleteBehavior.Cascade);

        // Retrieval is "chunks of these authorized versions": the version comes first.
        builder.HasIndex(c => new { c.DocumentVersionId, c.ChunkIndex }).IsUnique();
        builder.HasIndex(c => new { c.TenantId, c.CollectionId });
        builder.HasIndex(c => c.DocumentId);
    }
}
