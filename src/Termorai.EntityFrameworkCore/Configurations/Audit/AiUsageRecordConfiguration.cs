using Termorai.Constants;
using Termorai.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Audit;

public class AiUsageRecordConfiguration : IEntityTypeConfiguration<AiUsageRecord>
{
    public void Configure(EntityTypeBuilder<AiUsageRecord> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.AiUsageRecords, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(r => r.Operation).HasConversion<string>().HasMaxLength(AiUsageConstants.OperationMaxLength).IsRequired();
        builder.Property(r => r.Model).HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(r => r.FailureCode).HasMaxLength(ProcessingConstants.FailureCodeMaxLength);

        builder.HasIndex(r => new { r.TenantId, r.OccurredAt });
    }
}
