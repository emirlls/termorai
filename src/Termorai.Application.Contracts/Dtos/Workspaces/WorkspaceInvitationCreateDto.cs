using Termorai.Enums;

namespace Termorai.Dtos.Workspaces;

/// <param name="ValidityHours">How long the invitation link can be used; defaults to 72 hours.</param>
public record WorkspaceInvitationCreateDto(
    string Email,
    WorkspaceRole Role,
    int? ValidityHours
);
