using Termorai.Constants;
using Termorai.Entities.Workspaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Workspaces;

public class WorkspaceInvitationConfiguration : IEntityTypeConfiguration<WorkspaceInvitation>
{
    public void Configure(EntityTypeBuilder<WorkspaceInvitation> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.WorkspaceInvitations, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.Email).IsRequired().HasMaxLength(WorkspaceInvitationConstants.EmailMaxLength);
        builder.Property(i => i.TokenHash).IsRequired().HasMaxLength(WorkspaceInvitationConstants.TokenHashLength);
        builder.Property(i => i.Role).HasConversion<string>().HasMaxLength(WorkspaceConstants.RoleMaxLength).IsRequired();

        builder.HasIndex(i => i.TokenHash).IsUnique();
        builder.HasIndex(i => new { i.TenantId, i.Email });
    }
}
