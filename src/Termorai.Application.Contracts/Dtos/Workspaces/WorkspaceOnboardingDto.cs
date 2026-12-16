namespace Termorai.Dtos.Workspaces;

/// <param name="CanCreateWorkspace">
/// The platform allows it and the user is not a member of any workspace yet, so they may create their own.
/// </param>
public record WorkspaceOnboardingDto(bool CanCreateWorkspace);
