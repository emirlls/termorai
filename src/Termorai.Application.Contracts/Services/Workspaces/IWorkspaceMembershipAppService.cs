using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Workspaces;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Workspaces;

public interface IWorkspaceMembershipAppService : IApplicationService
{
    /// <summary>The workspaces the current user is an active member of.</summary>
    Task<List<WorkspaceMembershipDto>> GetMineAsync(CancellationToken cancellationToken = default);

    Task<List<WorkspaceMemberDto>> GetMembersAsync(WorkspaceMemberListInput input, CancellationToken cancellationToken = default);

    /// <summary>Changes a member's role and re-grants the role's permissions; the last administrator keeps the role.</summary>
    Task<WorkspaceMemberDto> ChangeRoleAsync(Guid id, WorkspaceMemberRoleUpdateDto input, CancellationToken cancellationToken = default);

    /// <summary>Removes a member's access to the workspace at once; their records stay.</summary>
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
