using System;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Termorai.Emailing;
using Termorai.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Termorai.Workspaces;

/// <summary>
/// Mails a workspace invitation with the Termorai template, in the language of the request that created it. The link
/// opens the web client's join page with the token filled in; the token is also printed to paste by hand.
/// A mail that cannot be sent is logged and reported as not sent: the invitation stays and its link can be shared.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IWorkspaceInvitationMailer))]
public class WorkspaceInvitationMailer : IWorkspaceInvitationMailer, ITransientDependency
{
    private const string AppName = "Termorai";
    private const string JoinPath = "join";

    private readonly IEmailSender _emailSender;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly IStringLocalizer<TermoraiResource> _localizer;
    private readonly IAppUrlProvider _appUrlProvider;
    private readonly ILogger<WorkspaceInvitationMailer> _logger;

    public WorkspaceInvitationMailer(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IStringLocalizer<TermoraiResource> localizer,
        IAppUrlProvider appUrlProvider,
        ILogger<WorkspaceInvitationMailer> logger
    )
    {
        _emailSender = emailSender;
        _templateRenderer = templateRenderer;
        _localizer = localizer;
        _appUrlProvider = appUrlProvider;
        _logger = logger;
    }

    public async Task<bool> SendAsync(WorkspaceInvitationMail mail, CancellationToken cancellationToken = default)
    {
        try
        {
            var root = (await _appUrlProvider.GetUrlAsync(AppName)).TrimEnd('/');
            var body = await _templateRenderer.RenderAsync(TermoraiEmailTemplates.WorkspaceInvitation, new
            {
                workspace = mail.WorkspaceName,
                role = _localizer[$"Enum:WorkspaceRole.{mail.Role}"].Value,
                token = mail.Token,
                expires_at = mail.ExpiresAt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + " (UTC)",
                link = $"{root}/{JoinPath}?token={UrlEncoder.Default.Encode(mail.Token)}"
            });

            await _emailSender.SendAsync(mail.Email, _localizer["Email:WorkspaceInvitation:Subject", mail.WorkspaceName], body);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "The invitation mail to the workspace {Workspace} could not be sent.", mail.WorkspaceName);
            return false;
        }
    }
}
