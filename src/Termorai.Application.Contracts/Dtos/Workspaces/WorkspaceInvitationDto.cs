using System;
using Termorai.Enums;

namespace Termorai.Dtos.Workspaces;

/// <param name="Token">The secret of the invitation link; returned only once, when the invitation is created.</param>
/// <param name="EmailSent">Whether the invitation was mailed to <paramref name="Email"/>; only known when it is created.</param>
public record WorkspaceInvitationDto(
    Guid Id,
    Guid TenantId,
    string Email,
    WorkspaceRole Role,
    DateTime ExpiresAt,
    bool IsAccepted,
    bool IsRevoked,
    string? Token,
    bool EmailSent = false
);
