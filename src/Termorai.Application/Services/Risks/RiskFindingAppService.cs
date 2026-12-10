using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Risks;
using Termorai.Entities.Risks;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Permissions.Risks;
using Termorai.Profiles.Risks;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Risks;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Risks;

[Authorize(RiskPermissions.Default)]
public class RiskFindingAppService : TermoraiAppService, IRiskFindingAppService
{
    private readonly IRiskFindingRepository _riskFindingRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;
    private readonly RiskMapper _riskMapper;

    public RiskFindingAppService(
        IRiskFindingRepository riskFindingRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager,
        RiskMapper riskMapper
    )
    {
        _riskFindingRepository = riskFindingRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
        _riskMapper = riskMapper;
    }

    public async Task<PagedResultDto<RiskFindingDto>> GetListAsync(RiskFindingListInput input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        var assignee = input.AssignedToMe ? userId : (Guid?)null;
        var totalCount = await _riskFindingRepository.GetCountInScopeAsync(scope, input.Status, input.MinSeverity, assignee, cancellationToken);
        var findings = await _riskFindingRepository.GetListInScopeAsync(
            scope, input.Status, input.MinSeverity, assignee, input.SkipCount, input.MaxResultCount, cancellationToken);
        var titles = await GetTitlesAsync(findings, cancellationToken);
        return new PagedResultDto<RiskFindingDto>(totalCount, findings.Select(f => _riskMapper.ToDto(f, titles.GetValueOrDefault(f.DocumentId))).ToList());
    }

    public async Task<List<RiskFindingDto>> GetByDocumentAsync(Guid documentId, Guid? versionId, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), documentId, cancellationToken);
        var id = versionId ?? document.CurrentVersionId;
        if (id is null)
        {
            return [];
        }

        var findings = await _riskFindingRepository.GetListByVersionAsync(id.Value, cancellationToken);
        return findings.Where(f => f.DocumentId == document.Id).Select(f => _riskMapper.ToDto(f, document.Title)).ToList();
    }

    [Authorize(RiskPermissions.Review)]
    public async Task<RiskFindingDto> UpdateStatusAsync(Guid id, RiskFindingStatusUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (finding, title, collectionId) = await GetFindingAsync(id, cancellationToken);
        finding.ChangeStatus(input.Status, input.Comment, CurrentUser.GetId(), Clock.Now);
        await _riskFindingRepository.UpdateAsync(finding, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.FindingStatusChanged, collectionId, finding.DocumentId, finding.Id,
            input.Status.ToString(), cancellationToken);
        return _riskMapper.ToDto(finding, title);
    }

    [Authorize(RiskPermissions.Review)]
    public async Task<RiskFindingDto> AssignAsync(Guid id, RiskFindingAssignDto input, CancellationToken cancellationToken = default)
    {
        var (finding, title, collectionId) = await GetFindingAsync(id, cancellationToken);
        if (input.AssigneeUserId is { } assignee
            && (await _workspaceMembershipRepository.GetActiveUserIdsAsync([assignee], cancellationToken)).Count == 0)
        {
            throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
        }

        finding.Assign(input.AssigneeUserId);
        await _riskFindingRepository.UpdateAsync(finding, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.FindingAssigned, collectionId, finding.DocumentId, finding.Id,
            cancellationToken: cancellationToken);
        return _riskMapper.ToDto(finding, title);
    }

    private async Task<(RiskFinding Finding, string Title, Guid CollectionId)> GetFindingAsync(Guid id, CancellationToken cancellationToken)
    {
        var finding = await _riskFindingRepository.FindAsync(id, cancellationToken: cancellationToken)
                      ?? throw new BusinessException(ExceptionCodes.RiskFinding.NotFound);
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), finding.DocumentId, cancellationToken);
        return (finding, document.Title, document.CollectionId);
    }

    private async Task<Dictionary<Guid, string>> GetTitlesAsync(IEnumerable<RiskFinding> findings, CancellationToken cancellationToken)
    {
        var ids = findings.Select(f => f.DocumentId).Distinct().ToList();
        var documents = await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken);
        return documents.ToDictionary(d => d.Id, d => d.Title);
    }
}
