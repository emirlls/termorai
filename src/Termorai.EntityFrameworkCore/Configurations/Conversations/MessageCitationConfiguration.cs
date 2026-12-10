using Termorai.Constants;
using Termorai.Entities.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Conversations;

public class MessageCitationConfiguration : IEntityTypeConfiguration<MessageCitation>
{
    public void Configure(EntityTypeBuilder<MessageCitation> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.MessageCitations, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.Label).IsRequired().HasMaxLength(ConversationConstants.SourceLabelMaxLength);
        builder.Property(c => c.SectionHeading).HasMaxLength(ChunkConstants.SectionHeadingMaxLength);
        builder.Property(c => c.Quote).IsRequired().HasMaxLength(ConversationConstants.QuoteMaxLength);

        builder.HasIndex(c => c.MessageId);
        builder.HasIndex(c => c.DocumentId);
    }
}
