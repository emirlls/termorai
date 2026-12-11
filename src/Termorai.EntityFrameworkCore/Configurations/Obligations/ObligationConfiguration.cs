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
        builder.Property(o => o.Recurrence).HasConversion<string>().HasMaxLength(ObligationConstants.EnumMaxLength).IsRequired();
        builder.Property(o => o.Title).HasMaxLength(ObligationConstants.TitleMaxLength);
        builder.Property(o => o.Description).HasMaxLength(ObligationConstants.DescriptionMaxLength);
        builder.Property(o => o.CompletionNote).HasMaxLength(ObligationConstants.NoteMaxLength);
        builder.Property(o => o.SourceFieldKeys).HasMaxLength(ObligationConstants.SourceFieldKeysMaxLength);
        builder.Ignore(o => o.IsDerived);
        builder.Ignore(o => o.SourceFieldKeyList);

        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(o => o.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => o.DocumentId);
        builder.HasIndex(o => new { o.TenantId, o.Status, o.DueDate });
        builder.HasIndex(o => new { o.TenantId, o.AssigneeUserId, o.Status });
    }
}
