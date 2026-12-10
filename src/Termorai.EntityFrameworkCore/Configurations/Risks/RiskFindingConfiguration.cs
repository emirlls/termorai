using Termorai.Constants;
using Termorai.Entities.Risks;
using Termorai.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Risks;

public class RiskFindingConfiguration : IEntityTypeConfiguration<RiskFinding>
{
    public void Configure(EntityTypeBuilder<RiskFinding> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.RiskFindings, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(f => f.TenantId).IsRequired();
        builder.Property(f => f.Source).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.RuleType).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength);
        builder.Property(f => f.Severity).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.MessageCode).IsRequired().HasMaxLength(RiskConstants.EnumMaxLength + 8);
        builder.Property(f => f.MessageArgumentsJson).IsRequired().HasMaxLength(RiskConstants.MessageArgumentsJsonMaxLength);
        builder.Property(f => f.EvidenceJson).IsRequired().HasColumnType(DatabaseConstants.TextColumnType);
        builder.Property(f => f.AffectedFieldKey).HasMaxLength(ExtractionConstants.FieldKeyMaxLength);
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.Comment).HasMaxLength(RiskConstants.CommentMaxLength);
        builder.Ignore(f => f.Evidence);
        builder.Ignore(f => f.MessageArguments);

        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(f => f.DocumentVersionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(f => new { f.DocumentVersionId, f.Status });
        builder.HasIndex(f => new { f.TenantId, f.Status, f.Severity });
    }
}
