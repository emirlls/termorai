using System;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Termorai.Emailing;
using Termorai.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp.Account.Emailing;
using Volo.Abp.Account.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Termorai.Account;

/// <summary>
/// Sends the account mails with the Termorai templates (brand header, button, how long the link lasts):
/// the password reset, replacing ABP's plain one (same link, which the web client's reset page reads), and
/// the e-mail confirmation, which ABP's open-source module does not have.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAccountEmailer), typeof(AccountEmailer), typeof(TermoraiAccountEmailer))]
public class TermoraiAccountEmailer : AccountEmailer
{
    /// <summary>AppUrlOptions entry of the web client's confirmation page.</summary>
    public const string EmailConfirmationUrlName = "Termorai.EmailConfirmation";

    private const string AppName = "Termorai";

    private readonly IStringLocalizer<TermoraiResource> _localizer;
    private readonly AbpPasswordResetTokenProviderOptions _resetTokenOptions;
    private readonly AbpEmailConfirmationTokenProviderOptions _confirmationTokenOptions;

    public TermoraiAccountEmailer(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IStringLocalizer<AccountResource> stringLocalizer,
        IAppUrlProvider appUrlProvider,
        ICurrentTenant currentTenant,
        IStringLocalizer<TermoraiResource> localizer,
        IOptions<AbpPasswordResetTokenProviderOptions> resetTokenOptions,
        IOptions<AbpEmailConfirmationTokenProviderOptions> confirmationTokenOptions
    ) : base(emailSender, templateRenderer, stringLocalizer, appUrlProvider, currentTenant)
    {
        _localizer = localizer;
        _resetTokenOptions = resetTokenOptions.Value;
        _confirmationTokenOptions = confirmationTokenOptions.Value;
    }

    /// <param name="returnUrl">A path of the web client, already checked to be local.</param>
    public virtual async Task SendEmailConfirmationLinkAsync(IdentityUser user, string token, string? returnUrl)
    {
        var url = await AppUrlProvider.GetUrlAsync(AppName, EmailConfirmationUrlName);
        var link = $"{url}?userId={user.Id}&token={UrlEncoder.Default.Encode(token)}";
        if (!string.IsNullOrEmpty(returnUrl))
        {
            link += "&returnUrl=" + UrlEncoder.Default.Encode(returnUrl);
        }

        var body = await TemplateRenderer.RenderAsync(TermoraiEmailTemplates.EmailConfirmation, new
        {
            link,
            valid_hours = (int)Math.Round(_confirmationTokenOptions.TokenLifespan.TotalHours)
        });

        await EmailSender.SendAsync(user.Email, _localizer["Email:EmailConfirmation:Subject"], body);
    }

    public override async Task SendPasswordResetLinkAsync(
        IdentityUser user,
        string resetToken,
        string appName,
        string? returnUrl = null,
        string? returnUrlHash = null)
    {
        var url = await AppUrlProvider.GetResetPasswordUrlAsync(appName);
        var link = $"{url}?userId={user.Id}&{TenantResolverConsts.DefaultTenantKey}={user.TenantId}&resetToken={UrlEncoder.Default.Encode(resetToken)}";
        if (!string.IsNullOrEmpty(returnUrl))
        {
            link += "&returnUrl=" + NormalizeReturnUrl(returnUrl);
        }

        if (!string.IsNullOrEmpty(returnUrlHash))
        {
            link += "&returnUrlHash=" + returnUrlHash;
        }

        var body = await TemplateRenderer.RenderAsync(TermoraiEmailTemplates.PasswordReset, new
        {
            link,
            valid_hours = (int)Math.Round(_resetTokenOptions.TokenLifespan.TotalHours)
        });

        await EmailSender.SendAsync(user.Email, _localizer["Email:PasswordReset:Subject"], body);
    }
}
