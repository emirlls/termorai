using Termorai.Constants;
using Termorai.Entities.Workspaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Workspaces;

public class WorkspaceSettingsConfiguration : IEntityTypeConfiguration<WorkspaceSettings>
{
    public void Configure(EntityTypeBuilder<WorkspaceSettings> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.WorkspaceSettings, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(s => s.TenantId).IsRequired();
        builder.Ignore(s => s.MaxUploadSizeInBytes);

        builder.HasIndex(s => s.TenantId).IsUnique();
    }
}
