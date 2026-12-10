using Termorai.Constants;
using Termorai.Entities.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Reviews;

public class ReviewStateChangeConfiguration : IEntityTypeConfiguration<ReviewStateChange>
{
    public void Configure(EntityTypeBuilder<ReviewStateChange> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ReviewStateChanges, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.FromStatus).HasConversion<string>().HasMaxLength(ReviewConstants.StatusMaxLength).IsRequired();
        builder.Property(c => c.ToStatus).HasConversion<string>().HasMaxLength(ReviewConstants.StatusMaxLength).IsRequired();
        builder.Property(c => c.Note).HasMaxLength(ReviewConstants.NoteMaxLength);

        builder.HasIndex(c => new { c.ReviewTaskId, c.ChangedAt });
    }
}
