using Termorai.Constants;
using Termorai.Entities.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Conversations;

public class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ConversationMessages, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(m => m.TenantId).IsRequired();
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(ConversationConstants.EnumMaxLength).IsRequired();
        builder.Property(m => m.Content).IsRequired().HasMaxLength(ConversationConstants.ContentMaxLength);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(ConversationConstants.EnumMaxLength).IsRequired();
        builder.Property(m => m.FailureCode).HasMaxLength(ConversationConstants.FailureCodeMaxLength);
        builder.Property(m => m.Model).HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(m => m.PromptVersion).HasMaxLength(ProcessingConstants.VersionLabelMaxLength);
        builder.Ignore(m => m.IsFinished);

        builder.HasMany(m => m.Citations).WithOne().HasForeignKey(c => c.MessageId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Citations).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<Conversation>().WithMany().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => new { m.ConversationId, m.CreationTime });
        builder.HasIndex(m => new { m.Status, m.NextAttemptAt });
    }
}
