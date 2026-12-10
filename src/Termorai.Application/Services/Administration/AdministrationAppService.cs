using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Dtos.Administration;
using Termorai.Extraction;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Administration;
using Termorai.Repositories.Audit;
using Termorai.Repositories.Processing;
using Volo.Abp.Users;

namespace Termorai.Services.Administration;

/// <summary>Operational views for workspace administrators: pipeline health, model profile and AI call metrics.</summary>
[Authorize(AdministrationPermissions.Default)]
public class AdministrationAppService : TermoraiAppService, IAdministrationAppService
{
    private const int RecentFailureCount = 20;

    private readonly IDocumentProcessingRunRepository _documentProcessingRunRepository;
    private readonly IAiUsageRecordRepository _aiUsageRecordRepository;
    private readonly IAiReadinessProvider _aiReadinessProvider;
    private readonly WorkspaceAccessManager _workspaceAccessManager;

    public AdministrationAppService(
        IDocumentProcessingRunRepository documentProcessingRunRepository,
        IAiUsageRecordRepository aiUsageRecordRepository,
        IAiReadinessProvider aiReadinessProvider,
        WorkspaceAccessManager workspaceAccessManager
    )
    {
        _documentProcessingRunRepository = documentProcessingRunRepository;
        _aiUsageRecordRepository = aiUsageRecordRepository;
        _aiReadinessProvider = aiReadinessProvider;
        _workspaceAccessManager = workspaceAccessManager;
    }

    public async Task<ProcessingHealthDto> GetProcessingHealthAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var counts = await _documentProcessingRunRepository.GetStatusCountsAsync(cancellationToken);
        var failures = await _documentProcessingRunRepository.GetRecentFailedAsync(RecentFailureCount, cancellationToken);
        return new ProcessingHealthDto(
            counts,
            failures.Select(r => new ProcessingFailureDto(
                r.Id, r.DocumentId, r.DocumentVersionId, r.CorrelationId, r.Stage, r.Status, r.FailureCode, r.Warnings, r.CompletedAt)).ToList());
    }

    public async Task<AiModelProfileDto> GetModelProfileAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var readiness = await _aiReadinessProvider.GetAsync(cancellationToken);
        return new AiModelProfileDto(
            readiness.Ready, readiness.ChatModel, readiness.EmbeddingModel, EmbeddingConstants.Dimensions,
            ProcessingConstants.PipelineVersion, ContractFieldCatalog.SchemaVersion);
    }

    public async Task<AiUsageMetricsDto> GetAiUsageAsync(AiUsageMetricsInput input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var days = Math.Clamp(input.Days ?? AiUsageConstants.DefaultMetricsDays, 1, AiUsageConstants.MetricsMaxDays);
        var records = await _aiUsageRecordRepository.GetListSinceAsync(Clock.Now.AddDays(-days), cancellationToken);
        return new AiUsageMetricsDto(
            days,
            records
                .GroupBy(r => r.Operation)
                .OrderBy(g => g.Key)
                .Select(g => new AiUsageOperationDto(
                    g.Key, g.Count(), g.Count(r => !r.Succeeded), g.Average(r => (double)r.DurationMilliseconds), g.Max(r => r.DurationMilliseconds)))
                .ToList());
    }
}
