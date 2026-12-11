using Termorai.Constants;
using Termorai.Entities.Holidays;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Holidays;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Holidays, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(h => h.TenantId).IsRequired();
        builder.Property(h => h.Name).IsRequired().HasMaxLength(HolidayConstants.NameMaxLength);

        builder.HasIndex(h => new { h.TenantId, h.Date }).IsUnique();
    }
}
