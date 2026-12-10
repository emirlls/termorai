using Termorai.Constants;
using Termorai.Entities.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Collections;

public class CollectionMemberConfiguration : IEntityTypeConfiguration<CollectionMember>
{
    public void Configure(EntityTypeBuilder<CollectionMember> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.CollectionMembers, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.HasKey(m => new { m.CollectionId, m.UserId });

        builder.HasIndex(m => new { m.TenantId, m.UserId });
    }
}
