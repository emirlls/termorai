using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Termorai.Workspaces;

/// <summary>Used when no host replaces it: invitations are shared by link only.</summary>
[Dependency(TryRegister = true)]
public class NullWorkspaceInvitationMailer : IWorkspaceInvitationMailer, ITransientDependency
{
    public Task<bool> SendAsync(WorkspaceInvitationMail mail, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
