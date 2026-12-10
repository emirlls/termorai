using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Risks;
using Termorai.Enums;
using Termorai.Models.Risks;
using Termorai.Repositories.Risks;
using Termorai.Risks;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Risks;

/// <summary>
/// Runs the workspace rules on a version. Open rule findings are replaced; a finding someone already decided on
/// (accepted, dismissed, resolved, needs review) is kept and not raised again for the same rule.
/// </summary>
public class RiskManager : DomainService
{
    private readonly IRiskRuleRepository _riskRuleRepository;
    private readonly IRiskFindingRepository _riskFindingRepository;
    private readonly RiskRuleEvaluator _riskRuleEvaluator;

    public RiskManager(IRiskRuleRepository riskRuleRepository, IRiskFindingRepository riskFindingRepository, RiskRuleEvaluator riskRuleEvaluator)
    {
        _riskRuleRepository = riskRuleRepository;
        _riskFindingRepository = riskFindingRepository;
        _riskRuleEvaluator = riskRuleEvaluator;
    }

    public async Task<List<RiskFinding>> EvaluateAsync(
        DocumentVersion version,
        RiskEvaluationInput input,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = version.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var rules = await _riskRuleRepository.GetListOrderedAsync(onlyEnabled: true, cancellationToken);
        var existing = await _riskFindingRepository.GetListByVersionAsync(version.Id, cancellationToken);

        var open = existing.Where(f => f is { Source: FindingSource.Rule, Status: RiskFindingStatus.Open }).ToList();
        await _riskFindingRepository.DeleteManyAsync(open, cancellationToken: cancellationToken);
        var decidedRules = existing.Except(open).Where(f => f.RuleId is not null).Select(f => f.RuleId!.Value).ToHashSet();

        var findings = new List<RiskFinding>();
        foreach (var rule in rules.Where(rule => !decidedRules.Contains(rule.Id)))
        {
            var match = _riskRuleEvaluator.Evaluate(rule, input);
            if (match is not null)
            {
                findings.Add(new RiskFinding(GuidGenerator.Create(), tenantId, version.DocumentId, version.Id, rule, match));
            }
        }

        await _riskFindingRepository.InsertManyAsync(findings, autoSave: true, cancellationToken);
        return findings;
    }

    /// <summary>Creates the default rules of a workspace that has none of the given type yet.</summary>
    public async Task SeedDefaultsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var existing = (await _riskRuleRepository.GetListOrderedAsync(onlyEnabled: false, cancellationToken))
            .Select(rule => rule.RuleType)
            .ToHashSet();
        var rules = DefaultRiskRules.All
            .Where(definition => !existing.Contains(definition.RuleType))
            .Select(definition => new RiskRule(
                GuidGenerator.Create(), tenantId, definition.RuleType, definition.Name, null, definition.Severity, definition.Parameters))
            .ToList();

        await _riskRuleRepository.InsertManyAsync(rules, autoSave: true, cancellationToken);
    }
}
