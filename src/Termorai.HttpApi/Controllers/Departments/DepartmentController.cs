using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Departments;
using Termorai.Dtos.Workspaces;
using Termorai.Permissions.Obligations;
using Termorai.Permissions.Workspaces;
using Termorai.Services.Departments;
using Volo.Abp;

namespace Termorai.Controllers.Departments;

[Authorize(WorkspacePermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class DepartmentController : TermoraiController, IDepartmentAppService
{
    private readonly IDepartmentAppService _departmentAppService;

    public DepartmentController(IDepartmentAppService departmentAppService)
    {
        _departmentAppService = departmentAppService;
    }

    [HttpGet("departments")]
    public async Task<List<DepartmentDto>> GetListAsync(CancellationToken cancellationToken = default)
        => await _departmentAppService.GetListAsync(cancellationToken);

    [HttpPost("departments")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<DepartmentDto> CreateAsync(DepartmentSaveDto input, CancellationToken cancellationToken = default)
        => await _departmentAppService.CreateAsync(input, cancellationToken);

    [HttpPut("departments/{id:guid}")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<DepartmentDto> UpdateAsync(Guid id, DepartmentSaveDto input, CancellationToken cancellationToken = default)
        => await _departmentAppService.UpdateAsync(id, input, cancellationToken);

    [HttpDelete("departments/{id:guid}")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await _departmentAppService.DeleteAsync(id, cancellationToken);

    [HttpPut("workspace-members/{membershipId:guid}/department")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceMemberDto> SetMemberDepartmentAsync(Guid membershipId, DepartmentAssignDto input, CancellationToken cancellationToken = default)
        => await _departmentAppService.SetMemberDepartmentAsync(membershipId, input, cancellationToken);

    [HttpPut("documents/{documentId:guid}/department")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task SetDocumentDepartmentAsync(Guid documentId, DepartmentAssignDto input, CancellationToken cancellationToken = default)
        => await _departmentAppService.SetDocumentDepartmentAsync(documentId, input, cancellationToken);
}
