using System.Threading.Tasks;
using Termorai.Emailing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Termorai.Account;

/// <summary>
/// ABP's account service, except that "forgot password" answers the same way for unknown addresses and for requests
/// over the mail limits. The stock version fails with "no user with this email", which lets anyone check who has an
/// account.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAccountAppService), typeof(AccountAppService))]
public class TermoraiAccountAppService : AccountAppService
{
    private const string PasswordResetMail = "password-reset";

    private readonly MailSendLimiter _mailSendLimiter;

    public TermoraiAccountAppService(
        IdentityUserManager userManager,
        IIdentityRoleRepository roleRepository,
        IAccountEmailer accountEmailer,
        IdentitySecurityLogManager identitySecurityLogManager,
        IOptions<IdentityOptions> identityOptions,
        MailSendLimiter mailSendLimiter
    ) : base(userManager, roleRepository, accountEmailer, identitySecurityLogManager, identityOptions)
    {
        _mailSendLimiter = mailSendLimiter;
    }

    public override async Task SendPasswordResetCodeAsync(SendPasswordResetCodeDto input)
    {
        IdentityUser? user = await UserManager.FindByEmailAsync(input.Email);
        if (user is null || !_mailSendLimiter.TryAcquire(PasswordResetMail, user.Id))
        {
            return;
        }

        await base.SendPasswordResetCodeAsync(input);
    }
}
