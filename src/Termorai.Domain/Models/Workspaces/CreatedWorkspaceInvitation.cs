using Termorai.Entities.Workspaces;

namespace Termorai.Models.Workspaces;

public sealed record CreatedWorkspaceInvitation(WorkspaceInvitation Invitation, string Token);
