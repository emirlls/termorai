using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Obligations;

public class ObligationProposalConfiguration : IEntityTypeConfiguration<ObligationProposal>
{
    public void Configure(EntityTypeBuilder<ObligationProposal> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ObligationProposals, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        const int enumLength = ObligationConstants.EnumMaxLength;
        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.Category).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Title).IsRequired().HasMaxLength(ObligationProposalConstants.TitleMaxLength);
        builder.Property(p => p.Description).HasMaxLength(ObligationProposalConstants.DescriptionMaxLength);
        builder.Property(p => p.ObligatedParty).HasMaxLength(ObligationProposalConstants.PartyMaxLength);
        builder.Property(p => p.ResponsibleParty).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Priority).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Evidence).IsRequired().HasMaxLength(ObligationProposalConstants.EvidenceMaxLength);
        builder.Property(p => p.Heading).HasMaxLength(ObligationProposalConstants.HeadingMaxLength);
        builder.Property(p => p.ClauseNumber).HasMaxLength(ObligationProposalConstants.ClauseNumberMaxLength);
        builder.Property(p => p.Quality).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Recurrence).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Anchor).HasConversion<string>().HasMaxLength(enumLength);
        builder.Property(p => p.OffsetUnit).HasConversion<string>().HasMaxLength(enumLength);
        builder.Property(p => p.ReferenceEvent).HasMaxLength(ObligationProposalConstants.ReferenceEventMaxLength);
        builder.Property(p => p.RuleText).HasMaxLength(ObligationProposalConstants.RuleTextMaxLength);
        builder.Property(p => p.Ambiguities).HasConversion<string>().HasMaxLength(ObligationProposalConstants.AmbiguitiesMaxLength).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(enumLength).IsRequired();
        builder.Property(p => p.Model).IsRequired().HasMaxLength(ObligationProposalConstants.ModelMaxLength);
        builder.Property(p => p.PromptVersion).IsRequired().HasMaxLength(ObligationProposalConstants.PromptVersionMaxLength);
        builder.Property(p => p.ReviewNote).HasMaxLength(ObligationProposalConstants.NoteMaxLength);
        builder.Ignore(p => p.IsOpen);
        builder.Ignore(p => p.MatchKey);

        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(p => p.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.DocumentId);
        builder.HasIndex(p => new { p.TenantId, p.Status });
        builder.HasIndex(p => p.ObligationId);
    }
}
