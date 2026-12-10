using Termorai.Constants;
using Termorai.Entities.Reviews;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Reviews;

public class VersionChangeReviewConfiguration : IEntityTypeConfiguration<VersionChangeReview>
{
    public void Configure(EntityTypeBuilder<VersionChangeReview> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.VersionChangeReviews, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.ChangeKey).IsRequired().HasMaxLength(ReviewConstants.ChangeKeyMaxLength);
        builder.Property(r => r.ChangeType).HasConversion<string>().HasMaxLength(ReviewConstants.StatusMaxLength).IsRequired();
        builder.Property(r => r.Note).HasMaxLength(ReviewConstants.NoteMaxLength);

        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(r => r.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.BaseVersionId, r.TargetVersionId, r.ChangeKey }).IsUnique();
    }
}
