using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Departments;
using Termorai.Dtos.Workspaces;
using Termorai.Entities.Departments;
using Termorai.Enums;
using Termorai.Identity;
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Obligations;
using Termorai.Permissions.Workspaces;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Departments;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Departments;

[Authorize(WorkspacePermissions.Default)]
public class DepartmentAppService : TermoraiAppService, IDepartmentAppService
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;
    private readonly IUserLookup _userLookup;
    private readonly WorkspaceMapper _workspaceMapper;

    public DepartmentAppService(
        IDepartmentRepository departmentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        IContractDocumentRepository contractDocumentRepository,
        WorkspaceAccessManager workspaceAccessManager,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager,
        IUserLookup userLookup,
        WorkspaceMapper workspaceMapper
    )
    {
        _departmentRepository = departmentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceAccessManager = workspaceAccessManager;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
        _userLookup = userLookup;
        _workspaceMapper = workspaceMapper;
    }

    public async Task<List<DepartmentDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var departments = await _departmentRepository.GetOrderedListAsync(cancellationToken);
        var members = (await _workspaceMembershipRepository.GetMemberListAsync(includeInactive: false, cancellationToken))
            .Where(m => m.DepartmentId is not null)
            .GroupBy(m => m.DepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var ids = departments.Select(d => d.Id).ToList();
        var documents = (await _contractDocumentRepository.GetListAsync(
                d => d.DepartmentId != null && ids.Contains(d.DepartmentId.Value) && d.Status != DocumentStatus.Archived,
                cancellationToken: cancellationToken))
            .GroupBy(d => d.DepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        return departments
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Description, members.GetValueOrDefault(d.Id), documents.GetValueOrDefault(d.Id)))
            .ToList();
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<DepartmentDto> CreateAsync(DepartmentSaveDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        await EnsureNameFreeAsync(input.Name, null, cancellationToken);
        if (await _departmentRepository.GetCountAsync(cancellationToken) >= DepartmentConstants.MaxCount)
        {
            throw new BusinessException(ExceptionCodes.Workspace.InvalidSettings);
        }

        var department = new Department(GuidGenerator.Create(), CurrentTenant.Id!.Value, input.Name, input.Description);
        await _departmentRepository.InsertAsync(department, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DepartmentChanged, targetId: department.Id, details: department.Name,
            cancellationToken: cancellationToken);
        return new DepartmentDto(department.Id, department.Name, department.Description, 0, 0);
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<DepartmentDto> UpdateAsync(Guid id, DepartmentSaveDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var department = await GetDepartmentAsync(id, cancellationToken);
        await EnsureNameFreeAsync(input.Name, id, cancellationToken);
        department.Update(input.Name, input.Description);
        await _departmentRepository.UpdateAsync(department, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DepartmentChanged, targetId: department.Id, details: department.Name,
            cancellationToken: cancellationToken);
        return (await GetListAsync(cancellationToken)).Single(d => d.Id == id);
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var department = await GetDepartmentAsync(id, cancellationToken);

        var members = (await _workspaceMembershipRepository.GetMemberListAsync(includeInactive: true, cancellationToken))
            .Where(m => m.DepartmentId == id)
            .ToList();
        members.ForEach(m => m.SetDepartment(null));
        await _workspaceMembershipRepository.UpdateManyAsync(members, cancellationToken: cancellationToken);

        var documents = await _contractDocumentRepository.GetListAsync(d => d.DepartmentId == id, cancellationToken: cancellationToken);
        documents.ForEach(d => d.SetDepartment(null));
        await _contractDocumentRepository.UpdateManyAsync(documents, cancellationToken: cancellationToken);

        await _departmentRepository.DeleteAsync(department, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DepartmentChanged, targetId: id, details: department.Name,
            cancellationToken: cancellationToken);
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceMemberDto> SetMemberDepartmentAsync(Guid membershipId, DepartmentAssignDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var membership = await _workspaceMembershipRepository.FindAsync(membershipId, cancellationToken: cancellationToken)
                         ?? throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
        if (input.DepartmentId is { } departmentId)
        {
            await GetDepartmentAsync(departmentId, cancellationToken);
        }

        membership.SetDepartment(input.DepartmentId);
        await _workspaceMembershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.MemberDepartmentChanged, targetId: membership.UserId,
            details: input.DepartmentId?.ToString(), cancellationToken: cancellationToken);
        var users = await _userLookup.GetAsync([membership.UserId], cancellationToken);
        return _workspaceMapper.ToMemberDto(membership, users.GetValueOrDefault(membership.UserId));
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task SetDocumentDepartmentAsync(Guid documentId, DepartmentAssignDto input, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), documentId, cancellationToken);
        document.EnsureNotArchived();
        if (input.DepartmentId is { } departmentId)
        {
            await GetDepartmentAsync(departmentId, cancellationToken);
        }

        document.SetDepartment(input.DepartmentId);
        await _contractDocumentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.DocumentDepartmentChanged, document.CollectionId, document.Id,
            input.DepartmentId, cancellationToken: cancellationToken);
    }

    private async Task<Department> GetDepartmentAsync(Guid id, CancellationToken cancellationToken) =>
        await _departmentRepository.FindAsync(id, cancellationToken: cancellationToken)
        ?? throw new BusinessException(ExceptionCodes.Department.NotFound);

    private async Task EnsureNameFreeAsync(string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (await _departmentRepository.NameExistsAsync(name, exceptId, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Department.NameTaken);
        }
    }
}
