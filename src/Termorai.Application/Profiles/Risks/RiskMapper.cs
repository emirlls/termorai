using System.Linq;
using Termorai.Dtos.Risks;
using Termorai.Entities.Risks;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Risks;

public class RiskMapper : ITransientDependency
{
    public RiskRuleDto ToDto(RiskRule rule)
    {
        var parameters = rule.Parameters;
        return new RiskRuleDto(
            rule.Id,
            rule.RuleType,
            rule.Name,
            rule.Description,
            rule.Severity,
            rule.IsEnabled,
            rule.Version,
            parameters.ThresholdDays,
            parameters.ExtraKeywords?.ToList() ?? []
        );
    }

    public RiskFindingDto ToDto(RiskFinding finding, string? documentTitle)
    {
        return new RiskFindingDto(
            finding.Id,
            finding.DocumentId,
            finding.DocumentVersionId,
            documentTitle,
            finding.Source,
            finding.RuleId,
            finding.RuleVersion,
            finding.RuleType,
            finding.Severity,
            finding.MessageCode,
            finding.MessageArguments,
            finding.Evidence.Select(e => new RiskEvidenceDto(e.FieldKey, e.Value, e.Excerpt, e.PageNumber, e.ChunkId)).ToList(),
            finding.AffectedFieldKey,
            finding.Status,
            finding.AssigneeUserId,
            finding.Comment,
            finding.CreationTime
        );
    }
}
