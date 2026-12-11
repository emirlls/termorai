using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Departments;
using Termorai.Dtos.Workspaces;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Departments;

public interface IDepartmentAppService : IApplicationService
{
    Task<List<DepartmentDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<DepartmentDto> CreateAsync(DepartmentSaveDto input, CancellationToken cancellationToken = default);

    Task<DepartmentDto> UpdateAsync(Guid id, DepartmentSaveDto input, CancellationToken cancellationToken = default);

    /// <summary>Deletes the department; its members and contracts are left without one.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<WorkspaceMemberDto> SetMemberDepartmentAsync(Guid membershipId, DepartmentAssignDto input, CancellationToken cancellationToken = default);

    /// <summary>Makes a department responsible for the contract and its obligations.</summary>
    Task SetDocumentDepartmentAsync(Guid documentId, DepartmentAssignDto input, CancellationToken cancellationToken = default);
}
