using Termorai.Constants;
using Termorai.Entities.Processing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Processing;

public class ProcessingStageAttemptConfiguration : IEntityTypeConfiguration<ProcessingStageAttempt>
{
    public void Configure(EntityTypeBuilder<ProcessingStageAttempt> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ProcessingStageAttempts, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(a => a.Stage).HasConversion<string>().HasMaxLength(ProcessingConstants.StageMaxLength).IsRequired();
        builder.Property(a => a.IdempotencyKey).IsRequired().HasMaxLength(ProcessingConstants.IdempotencyKeyMaxLength);
        builder.Property(a => a.FailureCode).HasMaxLength(ProcessingConstants.FailureCodeMaxLength);

        builder.HasIndex(a => new { a.ProcessingRunId, a.StartedAt });
    }
}
