using Termorai.Constants;
using Termorai.Entities.Risks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Risks;

public class RiskRuleConfiguration : IEntityTypeConfiguration<RiskRule>
{
    public void Configure(EntityTypeBuilder<RiskRule> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.RiskRules, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.RuleType).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength).IsRequired();
        builder.Property(r => r.Name).IsRequired().HasMaxLength(RiskConstants.NameMaxLength);
        builder.Property(r => r.Description).HasMaxLength(RiskConstants.DescriptionMaxLength);
        builder.Property(r => r.Severity).HasConversion<string>().HasMaxLength(RiskConstants.EnumMaxLength).IsRequired();
        builder.Property(r => r.ParametersJson).IsRequired().HasMaxLength(RiskConstants.ParametersJsonMaxLength);
        builder.Ignore(r => r.Parameters);

        builder.HasIndex(r => new { r.TenantId, r.RuleType });
    }
}
