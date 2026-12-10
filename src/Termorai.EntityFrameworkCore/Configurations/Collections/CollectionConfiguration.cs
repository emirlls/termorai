using Termorai.Constants;
using Termorai.Entities.Collections;
using Termorai.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Collections;

public class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Collections, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(CollectionConstants.NameMaxLength);
        builder.Property(c => c.Description).HasMaxLength(CollectionConstants.DescriptionMaxLength);
        builder.Property(c => c.Category).HasConversion<string>().HasMaxLength(CollectionConstants.CategoryMaxLength).IsRequired();
        // Existing collections keep today's meaning: contracts, visible to their members only.
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(CollectionConstants.CategoryMaxLength).IsRequired()
            .HasDefaultValue(CollectionKind.Contracts).HasSentinel((CollectionKind)0);
        builder.Property(c => c.Visibility).HasConversion<string>().HasMaxLength(CollectionConstants.CategoryMaxLength).IsRequired()
            .HasDefaultValue(CollectionVisibility.Restricted).HasSentinel((CollectionVisibility)0);

        builder.HasMany(c => c.Members).WithOne().HasForeignKey(m => m.CollectionId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Members).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(c => new { c.TenantId, c.Name });
        builder.HasIndex(c => new { c.TenantId, c.IsArchived });
    }
}
