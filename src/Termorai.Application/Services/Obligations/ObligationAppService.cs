using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Obligations;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Models.Obligations;
using Termorai.Permissions.Obligations;
using Termorai.Profiles.Obligations;
using Termorai.Repositories.Departments;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Obligations;

[Authorize(ObligationPermissions.Default)]
public class ObligationAppService : TermoraiAppService, IObligationAppService
{
    private readonly IObligationRepository _obligationRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly ObligationAccessResolver _obligationAccessResolver;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly AuditManager _auditManager;
    private readonly ObligationMapper _obligationMapper;

    public ObligationAppService(
        IObligationRepository obligationRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CollectionAccessResolver collectionAccessResolver,
        ObligationAccessResolver obligationAccessResolver,
        IDepartmentRepository departmentRepository,
        AuditManager auditManager,
        ObligationMapper obligationMapper
    )
    {
        _obligationRepository = obligationRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _obligationAccessResolver = obligationAccessResolver;
        _departmentRepository = departmentRepository;
        _auditManager = auditManager;
        _obligationMapper = obligationMapper;
    }

    private DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    public async Task<PagedResultDto<ObligationDto>> GetListAsync(ObligationListInput input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(userId, cancellationToken);
        var filter = new ObligationFilter(
            input.OverdueOnly ? ObligationStatus.Open : input.Status,
            input.AssignedToMe ? userId : null,
            null,
            input.DueFrom,
            input.DueTo,
            input.OverdueOnly ? Today : null,
            input.DepartmentId);
        var totalCount = await _obligationRepository.GetCountInScopeAsync(visibility, filter, cancellationToken);
        var obligations = await _obligationRepository.GetListInScopeAsync(visibility, filter, input.SkipCount, input.MaxResultCount, cancellationToken);
        var documents = await GetDocumentsAsync(obligations, cancellationToken);
        return new PagedResultDto<ObligationDto>(totalCount, obligations.Select(o => ToDto(o, documents.GetValueOrDefault(o.DocumentId))).ToList());
    }

    public async Task<ObligationReportDto> GetReportAsync(CancellationToken cancellationToken = default)
    {
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
        var rows = await _obligationRepository.GetReportAsync(visibility, Today, Today.AddDays(ObligationConstants.UpcomingDays), cancellationToken);
        var names = (await _departmentRepository.GetOrderedListAsync(cancellationToken)).ToDictionary(d => d.Id, d => d.Name);
        return new ObligationReportDto(
            ObligationConstants.UpcomingDays,
            rows
                .Select(r => new ObligationReportRowDto(
                    r.DepartmentId, r.DepartmentId is { } id ? names.GetValueOrDefault(id) : null, r.Open, r.Overdue, r.DueSoon, r.Completed))
                .OrderBy(r => r.DepartmentName is null)
                .ThenBy(r => r.DepartmentName)
                .ToList());
    }

    public async Task<List<ObligationDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
        var document = await _contractDocumentRepository.FindAsync(documentId, cancellationToken: cancellationToken)
                       ?? throw new BusinessException(ExceptionCodes.Document.NotFound);
        var obligations = (await _obligationRepository.GetListByDocumentAsync(document.Id, cancellationToken))
            .Where(o => visibility.Allows(document, o))
            .ToList();
        if (obligations.Count == 0 && !visibility.Scope.Allows(document.CollectionId))
        {
            throw new BusinessException(ExceptionCodes.Document.NotFound);
        }

        return obligations.Select(o => ToDto(o, document)).ToList();
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> CreateAsync(ObligationCreateDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var document = await _collectionAccessResolver.GetDocumentAsync(userId, input.DocumentId, cancellationToken);
        document.EnsureNotArchived();
        await EnsureMemberAsync(input.AssigneeUserId, cancellationToken);

        var obligation = Obligation.CreateManual(
            GuidGenerator.Create(), document.TenantId!.Value, document.Id, input.Title, input.Description, input.DueDate, input.Recurrence,
            input.ReminderDaysBefore);
        obligation.Assign(input.AssigneeUserId);
        await _obligationRepository.InsertAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationCreated, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return ToDto(obligation, document);
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> UpdateAsync(Guid id, ObligationUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        obligation.Update(input.Title, input.Description, input.DueDate, input.Recurrence, input.ReminderDaysBefore);
        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationUpdated, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return ToDto(obligation, document);
    }

    [Authorize(ObligationPermissions.Complete)]
    public async Task<ObligationDto> UpdateStatusAsync(Guid id, ObligationStatusUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var userId = CurrentUser.GetId();
        switch (input.Status)
        {
            case ObligationStatus.Completed:
                obligation.Complete(userId, input.Note, Clock.Now);
                break;
            case ObligationStatus.Dismissed:
                obligation.Dismiss(userId, input.Note, Clock.Now);
                break;
            default:
                obligation.Reopen();
                break;
        }

        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationStatusChanged, document.CollectionId, document.Id, obligation.Id,
            input.Status.ToString(), cancellationToken);
        return ToDto(obligation, document);
    }

    /// <summary>
    /// With <see cref="ObligationPermissions.Manage"/> to any active member; a department manager only hands out the
    /// obligations of their department's contracts, to members of that department.
    /// </summary>
    [Authorize(ObligationPermissions.Assign)]
    public async Task<ObligationDto> AssignAsync(Guid id, ObligationAssignDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        await EnsureMemberAsync(input.AssigneeUserId, cancellationToken);
        if (!await _collectionAccessResolver.IsGrantedAsync(CurrentUser.GetId(), ObligationPermissions.Manage))
        {
            var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
            var assigneeDepartment = input.AssigneeUserId is { } assignee
                ? (await _workspaceMembershipRepository.FindByUserIdAsync(assignee, cancellationToken))?.DepartmentId
                : visibility.ManagedDepartmentId;
            if (visibility.ManagedDepartmentId is null
                || document.DepartmentId != visibility.ManagedDepartmentId
                || assigneeDepartment != visibility.ManagedDepartmentId)
            {
                throw new BusinessException(ExceptionCodes.Department.OutsideDepartment);
            }
        }

        obligation.Assign(input.AssigneeUserId);
        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationAssigned, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return ToDto(obligation, document);
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        if (obligation.IsDerived)
        {
            throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
        }

        await _obligationRepository.DeleteAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationDeleted, document.CollectionId, document.Id, obligation.Id,
            obligation.Title, cancellationToken);
    }

    private ObligationDto ToDto(Obligation obligation, ContractDocument? document) =>
        _obligationMapper.ToDto(obligation, document?.Title, document?.DepartmentId, Today);

    private async Task<(Obligation Obligation, ContractDocument Document)> GetObligationAsync(Guid id, CancellationToken cancellationToken)
    {
        var (obligation, document, _) = await _obligationAccessResolver.GetObligationAsync(CurrentUser.GetId(), id, cancellationToken);
        return (obligation, document);
    }

    private async Task EnsureMemberAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is { } id && (await _workspaceMembershipRepository.GetActiveUserIdsAsync([id], cancellationToken)).Count == 0)
        {
            throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
        }
    }

    private async Task<Dictionary<Guid, ContractDocument>> GetDocumentsAsync(IEnumerable<Obligation> obligations, CancellationToken cancellationToken)
    {
        var ids = obligations.Select(o => o.DocumentId).Distinct().ToList();
        var documents = await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken);
        return documents.ToDictionary(d => d.Id);
    }
}
