using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Administration;
using Termorai.Permissions.Administration;
using Termorai.Services.Administration;
using Volo.Abp;

namespace Termorai.Controllers.Administration;

[Authorize(AdministrationPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class AdministrationController : TermoraiController, IAdministrationAppService
{
    private readonly IAdministrationAppService _administrationAppService;

    public AdministrationController(IAdministrationAppService administrationAppService)
    {
        _administrationAppService = administrationAppService;
    }

    /// <summary>Processing queue counts and the latest failures, with correlation ids.</summary>
    [HttpGet("administration/processing-health")]
    public async Task<ProcessingHealthDto> GetProcessingHealthAsync(CancellationToken cancellationToken = default)
        => await _administrationAppService.GetProcessingHealthAsync(cancellationToken);

    /// <summary>Models and versions in use.</summary>
    [HttpGet("administration/model-profile")]
    public async Task<AiModelProfileDto> GetModelProfileAsync(CancellationToken cancellationToken = default)
        => await _administrationAppService.GetModelProfileAsync(cancellationToken);

    /// <summary>Calls, failures and durations of the local AI operations.</summary>
    [HttpGet("administration/ai-usage")]
    public async Task<AiUsageMetricsDto> GetAiUsageAsync([FromQuery] AiUsageMetricsInput input, CancellationToken cancellationToken = default)
        => await _administrationAppService.GetAiUsageAsync(input, cancellationToken);
}
