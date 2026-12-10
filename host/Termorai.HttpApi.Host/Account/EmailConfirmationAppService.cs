using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Emailing;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Auditing;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Termorai.Account;

public class SendEmailConfirmationDto
{
    [Required]
    [StringLength(256)]
    public string UserNameOrEmail { get; set; } = default!;

    /// <summary>Relative path of the web client to come back to after confirming (e.g. an invitation).</summary>
    [StringLength(512)]
    public string? ReturnUrl { get; set; }
}

public class ConfirmEmailDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [DisableAuditing]
    public string Token { get; set; } = default!;
}

public interface IEmailConfirmationAppService : IApplicationService
{
    Task SendAsync(SendEmailConfirmationDto input);

    Task ConfirmAsync(ConfirmEmailDto input);
}

/// <summary>
/// E-mail confirmation, which ABP's open-source account module does not have. Accepting a workspace invitation needs a
/// confirmed address, so the web client asks for the mail (after registering, or from the reminder shown while the
/// address is unconfirmed), passing the page to return to.
/// </summary>
public class EmailConfirmationAppService : ApplicationService, IEmailConfirmationAppService
{
    private const string EmailConfirmationMail = "email-confirmation";

    private readonly IdentityUserManager _userManager;
    private readonly TermoraiAccountEmailer _accountEmailer;
    private readonly MailSendLimiter _mailSendLimiter;

    public EmailConfirmationAppService(
        IdentityUserManager userManager,
        TermoraiAccountEmailer accountEmailer,
        MailSendLimiter mailSendLimiter)
    {
        _userManager = userManager;
        _accountEmailer = accountEmailer;
        _mailSendLimiter = mailSendLimiter;
    }

    /// <summary>
    /// Answers the same way for unknown users, confirmed addresses and requests over the mail limits, so it
    /// cannot be used to find out who has an account.
    /// </summary>
    public virtual async Task SendAsync(SendEmailConfirmationDto input)
    {
        IdentityUser? user = await _userManager.FindByEmailAsync(input.UserNameOrEmail)
                             ?? await _userManager.FindByNameAsync(input.UserNameOrEmail);
        if (user is null || user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email)
            || !_mailSendLimiter.TryAcquire(EmailConfirmationMail, user.Id))
        {
            return;
        }

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        await _accountEmailer.SendEmailConfirmationLinkAsync(user, token, IsLocalPath(input.ReturnUrl) ? input.ReturnUrl : null);
    }

    /// <summary>Also succeeds for an address that is already confirmed, so opening the link twice is harmless.</summary>
    public virtual async Task ConfirmAsync(ConfirmEmailDto input)
    {
        var user = await _userManager.FindByIdAsync(input.UserId.ToString())
                   ?? throw new BusinessException(ExceptionCodes.Account.InvalidEmailConfirmationLink);
        if (user.EmailConfirmed)
        {
            return;
        }

        var result = await _userManager.ConfirmEmailAsync(user, input.Token);
        if (!result.Succeeded)
        {
            throw new BusinessException(ExceptionCodes.Account.InvalidEmailConfirmationLink);
        }
    }

    /// <summary>Only paths of the web client itself; anything else would turn the mail into an open redirect.</summary>
    private static bool IsLocalPath(string? value)
    {
        return !string.IsNullOrEmpty(value)
               && value[0] == '/'
               && (value.Length == 1 || (value[1] != '/' && value[1] != '\\'))
               && value.IndexOfAny(['\t', '\r', '\n']) < 0;
    }
}
