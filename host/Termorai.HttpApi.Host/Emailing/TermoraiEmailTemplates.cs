using Termorai.Localization;
using Volo.Abp.TextTemplating;
using Volo.Abp.TextTemplating.VirtualFiles;

namespace Termorai.Emailing;

public static class TermoraiEmailTemplates
{
    public const string Layout = "Termorai.Email.Layout";
    public const string PasswordReset = "Termorai.Email.PasswordReset";
    public const string EmailConfirmation = "Termorai.Email.EmailConfirmation";
    public const string ObligationReminder = "Termorai.Email.ObligationReminder";
    public const string WorkspaceInvitation = "Termorai.Email.WorkspaceInvitation";
}

/// <summary>
/// Branded HTML mails. One template file per mail; the texts come from the Termorai localization resource
/// (Email:* keys), so the mail is written in the language of the request.
/// </summary>
public class TermoraiEmailTemplateDefinitionProvider : TemplateDefinitionProvider
{
    public override void Define(ITemplateDefinitionContext context)
    {
        context.Add(
            new TemplateDefinition(TermoraiEmailTemplates.Layout, localizationResource: typeof(TermoraiResource), isLayout: true)
                .WithVirtualFilePath("/Emailing/Templates/Layout.tpl", isInlineLocalized: true),
            new TemplateDefinition(TermoraiEmailTemplates.PasswordReset, localizationResource: typeof(TermoraiResource), layout: TermoraiEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/PasswordReset.tpl", isInlineLocalized: true),
            new TemplateDefinition(TermoraiEmailTemplates.EmailConfirmation, localizationResource: typeof(TermoraiResource), layout: TermoraiEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/EmailConfirmation.tpl", isInlineLocalized: true),
            new TemplateDefinition(TermoraiEmailTemplates.ObligationReminder, localizationResource: typeof(TermoraiResource), layout: TermoraiEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/ObligationReminder.tpl", isInlineLocalized: true),
            new TemplateDefinition(TermoraiEmailTemplates.WorkspaceInvitation, localizationResource: typeof(TermoraiResource), layout: TermoraiEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/WorkspaceInvitation.tpl", isInlineLocalized: true)
        );
    }
}
