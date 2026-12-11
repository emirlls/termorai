using System;
using Termorai.Enums;

namespace Termorai.Dtos.Workspaces;

public record WorkspaceMemberDto(
    Guid Id,
    Guid UserId,
    string? UserName,
    string? Email,
    string? FullName,
    WorkspaceRole Role,
    DateTime JoinedAt,
    bool IsActive,
    Guid? DepartmentId
);
