using Termorai.Constants;
using Termorai.Entities.Extraction;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Extraction;

public class ExtractedFieldConfiguration : IEntityTypeConfiguration<ExtractedField>
{
    public void Configure(EntityTypeBuilder<ExtractedField> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ExtractedFields, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(f => f.TenantId).IsRequired();
        builder.Property(f => f.FieldKey).IsRequired().HasMaxLength(ExtractionConstants.FieldKeyMaxLength);
        builder.Property(f => f.ValueType).HasConversion<string>().HasMaxLength(ExtractionConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.AiValue).HasMaxLength(ExtractionConstants.ValueMaxLength);
        builder.Property(f => f.AiEvidence).HasMaxLength(ExtractionConstants.RawTextMaxLength);
        builder.Property(f => f.Quality).HasConversion<string>().HasMaxLength(ExtractionConstants.EnumMaxLength);
        builder.Property(f => f.Model).IsRequired().HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(f => f.PromptVersion).IsRequired().HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(f => f.SchemaVersion).IsRequired().HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(f => f.ReviewStatus).HasConversion<string>().HasMaxLength(ExtractionConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.HumanValue).HasMaxLength(ExtractionConstants.ValueMaxLength);
        builder.Property(f => f.ReviewNote).HasMaxLength(ExtractionConstants.NoteMaxLength);
        builder.Ignore(f => f.EffectiveValue);
        builder.Ignore(f => f.IsHumanVerified);

        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(f => f.DocumentVersionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(f => new { f.DocumentVersionId, f.FieldKey }).IsUnique();
        builder.HasIndex(f => new { f.TenantId, f.FieldKey });
    }
}
