using Termorai.Entities.Departments;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Documents;

public class ContractDocumentConfiguration : IEntityTypeConfiguration<ContractDocument>
{
    public void Configure(EntityTypeBuilder<ContractDocument> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.ContractDocuments, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.Title).IsRequired().HasMaxLength(ContractDocumentConstants.TitleMaxLength);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(ContractDocumentConstants.StatusMaxLength).IsRequired();
        builder.Property(d => d.Language).HasMaxLength(ContractDocumentConstants.LanguageMaxLength);
        builder.Ignore(d => d.IsArchived);

        builder.HasOne<Collection>().WithMany().HasForeignKey(d => d.CollectionId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.TenantId, d.CollectionId, d.Status });
        builder.HasIndex(d => new { d.TenantId, d.ArchivedAt });
        builder.HasOne<Department>().WithMany().HasForeignKey(d => d.DepartmentId).OnDelete(DeleteBehavior.SetNull);
    }
}
