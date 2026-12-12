using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Termorai.Dtos.Workspaces;
using Termorai.Enums;
using Termorai.Security;
using Termorai.Services.Workspaces;
using Xunit;

namespace Termorai.Workspaces;

/// <summary>An invitation goes to the invited address by itself; a mail server that fails must not lose the invitation.</summary>
public class WorkspaceInvitationMailTests : TermoraiApplicationTestBase
{
    private IWorkspaceInvitationAppService InvitationAppService => GetRequiredService<IWorkspaceInvitationAppService>();
    private FakeWorkspaceInvitationMailer Mailer => GetRequiredService<FakeWorkspaceInvitationMailer>();

    [Fact]
    public async Task A_new_invitation_is_mailed_to_the_invited_address_with_its_token()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);

        WorkspaceInvitationDto invitation;
        using (InWorkspace(WorkspaceA))
        {
            invitation = await InvitationAppService.CreateAsync(new WorkspaceInvitationCreateDto("zeynep@example.test", WorkspaceRole.Reviewer, 48));
        }

        invitation.EmailSent.ShouldBeTrue();
        var mail = Mailer.Sent.ShouldHaveSingleItem();
        mail.Email.ShouldBe("zeynep@example.test");
        mail.Role.ShouldBe(WorkspaceRole.Reviewer);
        mail.Token.ShouldBe(invitation.Token);
        mail.ExpiresAt.ShouldBe(invitation.ExpiresAt);
        mail.WorkspaceName.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task A_mail_that_cannot_be_sent_keeps_the_invitation_and_says_so()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.TenantAdmin);
        Mailer.Succeeds = false;

        WorkspaceInvitationDto invitation;
        using (InWorkspace(WorkspaceA))
        {
            invitation = await InvitationAppService.CreateAsync(new WorkspaceInvitationCreateDto("zeynep@example.test", WorkspaceRole.Reader, 48));
            invitation.EmailSent.ShouldBeFalse();
            invitation.Token.ShouldNotBeNullOrWhiteSpace();

            var pending = await InvitationAppService.GetPendingListAsync();
            pending.Select(i => i.Id).ShouldContain(invitation.Id);
        }
    }
}
