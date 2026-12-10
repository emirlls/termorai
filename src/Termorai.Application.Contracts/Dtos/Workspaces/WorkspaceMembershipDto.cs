using System;
using Termorai.Enums;

namespace Termorai.Dtos.Workspaces;

public record WorkspaceMembershipDto(
    Guid TenantId,
    string? WorkspaceName,
    WorkspaceRole Role,
    DateTime JoinedAt
);
