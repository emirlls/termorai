using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Termorai.Emailing;
using Termorai.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Termorai.Obligations;

/// <summary>
/// Mails an obligation reminder with the Termorai template, in the platform's first language (the reminder is sent by
/// a background worker, not a request). Users without a confirmed address get the in-app notification only.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IObligationReminderMailer))]
public class ObligationReminderMailer : IObligationReminderMailer, ITransientDependency
{
    private const string AppName = "Termorai";

    private readonly IEmailSender _emailSender;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly IIdentityUserRepository _identityUserRepository;
    private readonly IStringLocalizer<TermoraiResource> _localizer;
    private readonly IAppUrlProvider _appUrlProvider;
    private readonly ICurrentTenant _currentTenant;
    private readonly AbpLocalizationOptions _localizationOptions;

    public ObligationReminderMailer(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IIdentityUserRepository identityUserRepository,
        IStringLocalizer<TermoraiResource> localizer,
        IAppUrlProvider appUrlProvider,
        ICurrentTenant currentTenant,
        IOptions<AbpLocalizationOptions> localizationOptions
    )
    {
        _emailSender = emailSender;
        _templateRenderer = templateRenderer;
        _identityUserRepository = identityUserRepository;
        _localizer = localizer;
        _appUrlProvider = appUrlProvider;
        _currentTenant = currentTenant;
        _localizationOptions = localizationOptions.Value;
    }

    public async Task SendAsync(ObligationReminderMail mail, CancellationToken cancellationToken = default)
    {
        IdentityUser? user;
        using (_currentTenant.Change(null))
        {
            // Users are global (host side); the workspace only holds the membership.
            user = await _identityUserRepository.FindAsync(mail.UserId, includeDetails: false, cancellationToken);
        }

        if (user is not { EmailConfirmed: true } || string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        var language = _localizationOptions.Languages.FirstOrDefault()?.CultureName;
        using (language is null ? null : CultureHelper.Use(language))
        {
            var name = mail.Title ?? _localizer[$"Obligation:{mail.Kind}"];
            var root = (await _appUrlProvider.GetUrlAsync(AppName)).TrimEnd('/');
            var body = await _templateRenderer.RenderAsync(TermoraiEmailTemplates.ObligationReminder, new
            {
                overdue = mail.IsOverdue,
                obligation = name.ToString(),
                document = mail.DocumentTitle,
                due_date = mail.DueDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                link = $"{root}/documents/{mail.DocumentId}"
            });
            var subject = _localizer[mail.IsOverdue ? "Email:ObligationReminder:OverdueSubject" : "Email:ObligationReminder:DueSubject", name];
            await _emailSender.SendAsync(user.Email, subject, body);
        }
    }
}
