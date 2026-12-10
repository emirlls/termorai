using Termorai.Constants;
using Termorai.Entities.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Conversations;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Conversations, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Scope).HasConversion<string>().HasMaxLength(ConversationConstants.EnumMaxLength).IsRequired();
        builder.Property(c => c.Title).IsRequired().HasMaxLength(ConversationConstants.TitleMaxLength);

        builder.HasIndex(c => new { c.TenantId, c.UserId, c.LastMessageAt });
        builder.HasIndex(c => c.DocumentId);
    }
}
