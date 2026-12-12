using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Termorai.Emailing;
using Termorai.Enums;
using Termorai.Localization;
using Volo.Abp.Emailing;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;
using Xunit;

namespace Termorai.Workspaces;

/// <summary>The mail must open the web client's join page with the token, and a failing mail server must not fail the invitation.</summary>
public class WorkspaceInvitationMailerTests
{
    private static readonly WorkspaceInvitationMail Mail = new(
        "zeynep@example.test", "Leylek Teknoloji", WorkspaceRole.TenantAdmin, "abc+/=_-1", new DateTime(2027, 1, 15, 9, 30, 0, DateTimeKind.Utc));

    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly ITemplateRenderer _templateRenderer = Substitute.For<ITemplateRenderer>();
    private readonly IAppUrlProvider _appUrlProvider = Substitute.For<IAppUrlProvider>();
    private readonly IStringLocalizer<TermoraiResource> _localizer = Substitute.For<IStringLocalizer<TermoraiResource>>();
    private object? _model;

    public WorkspaceInvitationMailerTests()
    {
        _appUrlProvider.GetUrlAsync("Termorai").Returns("https://app.example.test/");
        _localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), "text:" + call.Arg<string>()));
        _localizer[Arg.Any<string>(), Arg.Any<object[]>()].Returns(call => new LocalizedString(call.Arg<string>(), "subject"));
        _templateRenderer
            .RenderAsync(TermoraiEmailTemplates.WorkspaceInvitation, Arg.Do<object?>(model => _model = model), Arg.Any<string?>(), Arg.Any<Dictionary<string, object>?>())
            .Returns("<html>body</html>");
    }

    [Fact]
    public async Task The_mail_links_to_the_join_page_with_the_encoded_token()
    {
        var sent = await CreateMailer().SendAsync(Mail);

        sent.ShouldBeTrue();
        Read("link").ShouldBe("https://app.example.test/join?token=abc%2B%2F%3D_-1");
        Read("token").ShouldBe(Mail.Token);
        Read("workspace").ShouldBe("Leylek Teknoloji");
        Read("role").ShouldBe("text:Enum:WorkspaceRole.TenantAdmin");
        Read("expires_at").ShouldBe("15.01.2027 09:30 (UTC)");
        await _emailSender.Received(1).SendAsync("zeynep@example.test", "subject", "<html>body</html>", Arg.Any<bool>(), Arg.Any<AdditionalEmailSendingArgs?>());
    }

    [Fact]
    public async Task A_failing_mail_server_is_reported_as_not_sent_instead_of_thrown()
    {
        _emailSender
            .SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<AdditionalEmailSendingArgs?>())
            .ThrowsAsync(new InvalidOperationException("SMTP timed out"));

        var sent = await CreateMailer().SendAsync(Mail);

        sent.ShouldBeFalse();
    }

    private WorkspaceInvitationMailer CreateMailer() =>
        new(_emailSender, _templateRenderer, _localizer, _appUrlProvider, NullLogger<WorkspaceInvitationMailer>.Instance);

    private string? Read(string property) => _model?.GetType().GetProperty(property)?.GetValue(_model)?.ToString();
}
