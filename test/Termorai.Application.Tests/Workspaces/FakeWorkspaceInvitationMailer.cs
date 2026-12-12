using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Termorai.Workspaces;

/// <summary>Keeps the invitation mails instead of sending them; <see cref="Succeeds"/> plays a working or failing mail server.</summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IWorkspaceInvitationMailer), typeof(FakeWorkspaceInvitationMailer))]
public class FakeWorkspaceInvitationMailer : IWorkspaceInvitationMailer, ISingletonDependency
{
    public List<WorkspaceInvitationMail> Sent { get; } = [];

    public bool Succeeds { get; set; } = true;

    public Task<bool> SendAsync(WorkspaceInvitationMail mail, CancellationToken cancellationToken = default)
    {
        Sent.Add(mail);
        return Task.FromResult(Succeeds);
    }
}
