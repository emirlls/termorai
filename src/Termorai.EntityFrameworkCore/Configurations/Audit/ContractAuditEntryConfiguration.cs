using Termorai.Constants;
using Termorai.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Audit;

public class ContractAuditEntryConfiguration : IEntityTypeConfiguration<ContractAuditEntry>
{
    public void Configure(EntityTypeBuilder<ContractAuditEntry> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.AuditEntries, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(AuditConstants.ActionMaxLength).IsRequired();
        builder.Property(e => e.Details).HasMaxLength(AuditConstants.DetailsMaxLength);

        builder.HasIndex(e => new { e.TenantId, e.OccurredAt });
        builder.HasIndex(e => new { e.TenantId, e.DocumentId });
    }
}
