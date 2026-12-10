using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace Termorai.Account;

/// <summary>E-mail confirmation next to ABP's account endpoints. Anonymous.</summary>
[RemoteService(Name = "AbpAccountPublic")]
[Area("account")]
[Route("api/account")]
public class EmailConfirmationController : AbpControllerBase, IEmailConfirmationAppService
{
    private readonly IEmailConfirmationAppService _emailConfirmationAppService;

    public EmailConfirmationController(IEmailConfirmationAppService emailConfirmationAppService)
    {
        _emailConfirmationAppService = emailConfirmationAppService;
    }

    /// <summary>Mails a confirmation link. Same answer whether or not the user exists.</summary>
    [HttpPost("send-email-confirmation")]
    public Task SendAsync(SendEmailConfirmationDto input) => _emailConfirmationAppService.SendAsync(input);

    /// <summary>Confirms the address from the mailed link.</summary>
    [HttpPost("confirm-email")]
    public Task ConfirmAsync(ConfirmEmailDto input) => _emailConfirmationAppService.ConfirmAsync(input);
}
