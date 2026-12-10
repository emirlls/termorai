namespace Termorai.Models.Workspaces;

/// <param name="Value">The secret sent to the invitee; it is never stored.</param>
/// <param name="Hash">What the invitation stores to find the token again.</param>
public sealed record GeneratedInvitationToken(string Value, string Hash);
