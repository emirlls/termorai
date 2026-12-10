using Termorai.Constants;
using Termorai.Entities.Reviews;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Reviews;

public class ReviewTaskConfiguration : IEntityTypeConfiguration<ReviewTask>
{
    public void Configure(EntityTypeBuilder<ReviewTask> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ReviewTasks, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.Title).IsRequired().HasMaxLength(ReviewConstants.TitleMaxLength);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(ReviewConstants.StatusMaxLength).IsRequired();

        builder.HasMany(t => t.Comments).WithOne().HasForeignKey(c => c.ReviewTaskId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(t => t.StateChanges).WithOne().HasForeignKey(c => c.ReviewTaskId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Comments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(t => t.StateChanges).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(t => t.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => new { t.TenantId, t.Status });
        builder.HasIndex(t => new { t.TenantId, t.AssigneeUserId, t.Status });
        builder.HasIndex(t => t.DocumentId);
    }
}
