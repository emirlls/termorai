using Volo.Abp.Emailing;
using Volo.Abp.Settings;

namespace Termorai.Emailing;

/// <summary>
/// The SMTP password (the Resend API key) is supplied in plain text through configuration (an environment variable
/// on the server), not through the encrypted settings table. Marked as not encrypted so ABP does not try to decrypt
/// it and log a warning on every mail.
/// </summary>
public class SmtpSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var password = context.GetOrNull(EmailSettingNames.Smtp.Password);
        if (password is not null)
        {
            password.IsEncrypted = false;
        }
    }
}
