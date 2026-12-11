using Termorai.Constants;
using Termorai.Entities.Departments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Departments;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Departments, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.Name).IsRequired().HasMaxLength(DepartmentConstants.NameMaxLength);
        builder.Property(d => d.Description).HasMaxLength(DepartmentConstants.DescriptionMaxLength);

        builder.HasIndex(d => new { d.TenantId, d.Name }).IsUnique();
    }
}
