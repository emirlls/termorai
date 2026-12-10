using Termorai.Constants;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Documents;

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.DocumentVersions, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(v => v.TenantId).IsRequired();
        builder.Property(v => v.FileName).IsRequired().HasMaxLength(ContractDocumentConstants.FileNameMaxLength);
        builder.Property(v => v.ContentType).IsRequired().HasMaxLength(ContractDocumentConstants.ContentTypeMaxLength);
        builder.Property(v => v.Sha256).IsRequired().HasMaxLength(ContractDocumentConstants.Sha256Length).IsFixedLength();
        builder.Property(v => v.BlobName).IsRequired().HasMaxLength(ContractDocumentConstants.BlobNameMaxLength);
        builder.Property(v => v.PagesBlobName).HasMaxLength(ContractDocumentConstants.BlobNameMaxLength);
        builder.Property(v => v.Language).HasMaxLength(ContractDocumentConstants.LanguageMaxLength);

        builder.HasOne<ContractDocument>().WithMany().HasForeignKey(v => v.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.DocumentId, v.VersionNumber }).IsUnique();
        builder.HasIndex(v => new { v.DocumentId, v.Sha256 });
    }
}
