using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Constants;
using Termorai.Dtos.Risks;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Models.Risks;
using Termorai.Permissions.Risks;
using Termorai.Profiles.Risks;
using Termorai.Repositories.Risks;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Risks;

[Authorize(RiskPermissions.Default)]
public class RiskRuleAppService : TermoraiAppService, IRiskRuleAppService
{
    private readonly IRiskRuleRepository _riskRuleRepository;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly AuditManager _auditManager;
    private readonly RiskMapper _riskMapper;

    public RiskRuleAppService(
        IRiskRuleRepository riskRuleRepository,
        WorkspaceAccessManager workspaceAccessManager,
        AuditManager auditManager,
        RiskMapper riskMapper
    )
    {
        _riskRuleRepository = riskRuleRepository;
        _workspaceAccessManager = workspaceAccessManager;
        _auditManager = auditManager;
        _riskMapper = riskMapper;
    }

    public async Task<List<RiskRuleDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var rules = await _riskRuleRepository.GetListOrderedAsync(onlyEnabled: false, cancellationToken);
        return rules.Select(_riskMapper.ToDto).ToList();
    }

    /// <summary>Takes effect on the next evaluation (new upload, retry or field review); existing findings keep their rule version.</summary>
    [Authorize(RiskPermissions.ManageRules)]
    public async Task<RiskRuleDto> UpdateAsync(Guid id, RiskRuleUpdateDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var rule = await _riskRuleRepository.FindAsync(id, cancellationToken: cancellationToken)
                   ?? throw new BusinessException(ExceptionCodes.RiskRule.NotFound);
        var keywords = input.ExtraKeywords?.Select(k => k.Trim()).Where(k => k.Length > 0).Distinct().ToList();
        rule.Update(input.Name, input.Description, input.Severity, input.IsEnabled, new RiskRuleParameters(input.ThresholdDays, keywords));
        await _riskRuleRepository.UpdateAsync(rule, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.RiskRuleChanged, targetId: rule.Id,
            details: $"{rule.RuleType} v{rule.Version}", cancellationToken: cancellationToken);
        return _riskMapper.ToDto(rule);
    }
}
