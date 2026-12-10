using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Risks;
using Termorai.Permissions.Risks;
using Termorai.Services.Risks;
using Volo.Abp;

namespace Termorai.Controllers.Risks;

[Authorize(RiskPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class RiskRuleController : TermoraiController, IRiskRuleAppService
{
    private readonly IRiskRuleAppService _riskRuleAppService;

    public RiskRuleController(IRiskRuleAppService riskRuleAppService)
    {
        _riskRuleAppService = riskRuleAppService;
    }

    [HttpGet("risk-rules")]
    public async Task<List<RiskRuleDto>> GetListAsync(CancellationToken cancellationToken = default)
        => await _riskRuleAppService.GetListAsync(cancellationToken);

    /// <summary>Changes a rule; the rule's version goes up and later evaluations use it.</summary>
    [HttpPut("risk-rules/{id:guid}")]
    [Authorize(RiskPermissions.ManageRules)]
    public async Task<RiskRuleDto> UpdateAsync(Guid id, RiskRuleUpdateDto input, CancellationToken cancellationToken = default)
        => await _riskRuleAppService.UpdateAsync(id, input, cancellationToken);
}
