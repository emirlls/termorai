using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Obligations;

public class ObligationConfiguration : IEntityTypeConfiguration<Obligation>
{
    public void Configure(EntityTypeBuilder<Obligation> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Obligations, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(o => o.TenantId).IsRequired();
        builder.Property(o => o.Kind).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Source).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.BusinessDayRule).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Anchor).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.OffsetUnit).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Recurrence).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Title).HasMaxLength(ObligationConstants.TitleMaxLength);
        builder.Property(o => o.Description).HasMaxLength(ObligationConstants.DescriptionMaxLength);
        builder.Property(o => o.CompletionNote).HasMaxLength(ObligationConstants.NoteMaxLength);
        builder.Property(o => o.SourceFieldKeys).HasMaxLength(ObligationConstants.SourceFieldKeysMaxLength);
        builder.Property(o => o.Category).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Priority).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.ResponsibleParty).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.SourceExcerpt).HasMaxLength(ObligationProposalConstants.EvidenceMaxLength);
        builder.Property(o => o.SourceClauseNumber).HasMaxLength(ObligationProposalConstants.ClauseNumberMaxLength);
        builder.Property(o => o.PendingChangeKind).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength);
        builder.Property(o => o.DeclinedChangeKind).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength);
        builder.Ignore(o => o.PendingChange);
        builder.Ignore(o => o.IsDerived);
        builder.Ignore(o => o.SourceFieldKeyList);
        builder.Ignore(o => o.Schedule);
        builder.Ignore(o => o.AssigneeUserIds);

        builder.OwnsMany(o => o.Assignees, assignee =>
        {
            assignee.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ObligationAssignees, TermoraiDbProperties.DbSchema);
            assignee.WithOwner().HasForeignKey(a => a.ObligationId);
            // A generated key: a new assignee of a loaded obligation is then inserted, not taken for an existing row.
            assignee.Property<int>("Id").ValueGeneratedOnAdd();
            assignee.HasKey("Id");
            assignee.HasIndex(a => new { a.ObligationId, a.UserId }).IsUnique();
            assignee.HasIndex(a => a.UserId);
        });
        builder.Navigation(o => o.Assignees).HasField("_assignees").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(o => o.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => o.DocumentId);
        builder.HasIndex(o => o.ProposalId);
        builder.HasIndex(o => new { o.TenantId, o.Status, o.DueDate });
    }
}
