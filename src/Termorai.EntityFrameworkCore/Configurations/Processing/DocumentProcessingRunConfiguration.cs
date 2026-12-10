using Termorai.Constants;
using Termorai.Entities.Processing;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Processing;

public class DocumentProcessingRunConfiguration : IEntityTypeConfiguration<DocumentProcessingRun>
{
    public void Configure(EntityTypeBuilder<DocumentProcessingRun> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ProcessingRuns, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.PipelineVersion).IsRequired().HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(r => r.Stage).HasConversion<string>().HasMaxLength(ProcessingConstants.StageMaxLength).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(ProcessingConstants.StageMaxLength).IsRequired();
        builder.Property(r => r.FailureCode).HasMaxLength(ProcessingConstants.FailureCodeMaxLength);
        builder.Property(r => r.ParserVersion).HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(r => r.EmbeddingModel).HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(r => r.EmbeddingInputVersion).HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(r => r.ExtractionModel).HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(r => r.ExtractionPromptVersion).HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(r => r.ExtractionSchemaVersion).HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Property(r => r.WarningsJson).IsRequired().HasMaxLength(ProcessingConstants.WarningsJsonMaxLength);
        builder.Ignore(r => r.IdempotencyKey);
        builder.Ignore(r => r.Warnings);
        builder.Ignore(r => r.IsFinished);

        builder.HasMany(r => r.Attempts).WithOne().HasForeignKey(a => a.ProcessingRunId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Attempts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(r => r.DocumentVersionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => r.DocumentVersionId).IsUnique();
        builder.HasIndex(r => new { r.Status, r.NextAttemptAt });
        builder.HasIndex(r => r.DocumentId);
    }
}
