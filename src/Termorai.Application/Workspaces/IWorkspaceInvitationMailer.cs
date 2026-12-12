using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Enums;

namespace Termorai.Workspaces;

/// <param name="Email">The address as the inviter typed it (the invitation itself keeps a normalized copy).</param>
/// <param name="Token">The invitation's secret; the mail carries it in the join link and as a code to paste.</param>
public sealed record WorkspaceInvitationMail(
    string Email,
    string WorkspaceName,
    WorkspaceRole Role,
    string Token,
    DateTime ExpiresAt
);

/// <summary>
/// Mails a new invitation to the invited address. The host renders and sends it; without one, nothing is mailed and
/// the inviter shares the link by hand.
/// </summary>
public interface IWorkspaceInvitationMailer
{
    /// <returns>Whether the mail was handed to the mail server. A failure never undoes the invitation.</returns>
    Task<bool> SendAsync(WorkspaceInvitationMail mail, CancellationToken cancellationToken = default);
}
