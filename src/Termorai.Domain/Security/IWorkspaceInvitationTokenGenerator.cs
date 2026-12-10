using Termorai.Models.Workspaces;

namespace Termorai.Security;

public interface IWorkspaceInvitationTokenGenerator
{
    GeneratedInvitationToken Generate();

    string Hash(string value);
}
