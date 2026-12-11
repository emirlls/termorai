using Termorai.Constants;
using Termorai.Entities.Obligations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Obligations;

public class ObligationEvidenceConfiguration : IEntityTypeConfiguration<ObligationEvidence>
{
    public void Configure(EntityTypeBuilder<ObligationEvidence> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ObligationEvidence, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.FileName).IsRequired().HasMaxLength(ObligationConstants.EvidenceFileNameMaxLength);
        builder.Property(e => e.ContentType).IsRequired().HasMaxLength(ObligationConstants.EvidenceContentTypeMaxLength);
        builder.Property(e => e.BlobName).IsRequired().HasMaxLength(64);

        // No cascade: rows are removed together with their blobs by ObligationEvidenceManager.
        builder.HasOne<Obligation>().WithMany().HasForeignKey(e => e.ObligationId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.ObligationId);
        builder.HasIndex(e => e.DocumentId);
    }
}
