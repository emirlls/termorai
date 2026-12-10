using Termorai.Dtos.Workspaces;

namespace Termorai.Dtos.Platform;

/// <param name="AdminInvitation">Carries the invitation token, returned only this once.</param>
public record PlatformWorkspaceCreatedDto(
    PlatformWorkspaceDto Workspace,
    WorkspaceInvitationDto AdminInvitation
);
