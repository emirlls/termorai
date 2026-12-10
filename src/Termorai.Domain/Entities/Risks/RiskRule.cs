using System;
using System.Text.Json;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Risks;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Risks;

/// <summary>
/// A deterministic check configured by a workspace. Every change increments <see cref="Version"/>; findings record
/// the version they were produced with, so an older finding can be traced to the rule as it was then.
/// </summary>
public class RiskRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Guid? TenantId { get; private set; }
    public RiskRuleType RuleType { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public RiskSeverity Severity { get; private set; }
    public bool IsEnabled { get; private set; }
    public int Version { get; private set; }
    public string ParametersJson { get; private set; } = "{}";

    protected RiskRule()
    {
    }

    public RiskRule(
        Guid id,
        Guid tenantId,
        RiskRuleType ruleType,
        string name,
        string? description,
        RiskSeverity severity,
        RiskRuleParameters parameters
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        RuleType = Enum.IsDefined(ruleType) ? ruleType : throw new BusinessException(ExceptionCodes.RiskRule.InvalidParameters);
        Version = 0;
        Update(name, description, severity, true, parameters);
    }

    public RiskRuleParameters Parameters =>
        JsonSerializer.Deserialize<RiskRuleParameters>(ParametersJson, JsonOptions) ?? new RiskRuleParameters();

    public void Update(string name, string? description, RiskSeverity severity, bool isEnabled, RiskRuleParameters parameters)
    {
        if (!Enum.IsDefined(severity) || parameters.ThresholdDays is < 0 or > 3_650)
        {
            throw new BusinessException(ExceptionCodes.RiskRule.InvalidParameters);
        }

        var json = JsonSerializer.Serialize(parameters, JsonOptions);
        if (json.Length > RiskConstants.ParametersJsonMaxLength)
        {
            throw new BusinessException(ExceptionCodes.RiskRule.InvalidParameters);
        }

        Name = Check.NotNullOrWhiteSpace(name, nameof(name), RiskConstants.NameMaxLength).Trim();
        Description = Check.Length(description.TrimToNull(), nameof(description), RiskConstants.DescriptionMaxLength);
        Severity = severity;
        IsEnabled = isEnabled;
        ParametersJson = json;
        Version++;
    }
}
