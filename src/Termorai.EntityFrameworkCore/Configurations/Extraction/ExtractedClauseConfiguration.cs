using Termorai.Constants;
using Termorai.Entities.Extraction;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Extraction;

public class ExtractedClauseConfiguration : IEntityTypeConfiguration<ExtractedClause>
{
    public void Configure(EntityTypeBuilder<ExtractedClause> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ExtractedClauses, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.ClauseType).HasConversion<string>().HasMaxLength(ExtractionConstants.EnumMaxLength).IsRequired();
        builder.Property(c => c.Heading).HasMaxLength(ExtractionConstants.ClauseHeadingMaxLength);
        builder.Property(c => c.Excerpt).IsRequired().HasMaxLength(ExtractionConstants.ClauseTextMaxLength);
        builder.Property(c => c.Quality).HasConversion<string>().HasMaxLength(ExtractionConstants.EnumMaxLength).IsRequired();

        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(c => c.DocumentVersionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => new { c.DocumentVersionId, c.ClauseType });
    }
}
