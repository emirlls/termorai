using System;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.TenantManagement;

namespace Termorai;

[DependsOn(
    typeof(TermoraiDomainModule),
    typeof(TermoraiApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpMapperlyModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpDistributedLockingAbstractionsModule),
    typeof(AbpIdentityDomainModule),
    typeof(AbpPermissionManagementDomainModule),
    typeof(AbpTenantManagementDomainModule)
)]
public class TermoraiApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMapperlyObjectMapper<TermoraiApplicationModule>();

        var configuration = context.Services.GetConfiguration();
        var aiOptions = configuration.GetSection(LocalAiServiceOptions.SectionName).Get<LocalAiServiceOptions>()
                        ?? new LocalAiServiceOptions();
        var baseAddress = LocalAiServiceUrlValidator.Validate(aiOptions.BaseUrl);
        context.Services.Configure<LocalAiServiceOptions>(configuration.GetSection(LocalAiServiceOptions.SectionName));

        context.Services.AddHttpClient<IDocumentTextExtractor, LocalAiDocumentTextExtractor>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(aiOptions.GetDocumentExtractTimeoutSeconds());
        });
        context.Services.AddHttpClient<IEmbeddingProvider, LocalAiEmbeddingProvider>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(aiOptions.GetEmbeddingTimeoutSeconds());
        });
        context.Services.AddHttpClient<IContractExtractionProvider, LocalAiContractExtractionProvider>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(aiOptions.GetContractExtractTimeoutSeconds());
        });
        context.Services.AddHttpClient<IAssistantProvider, LocalAiAssistantProvider>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(aiOptions.GetChatTimeoutSeconds());
        });
        context.Services.AddHttpClient<IAiReadinessProvider, LocalAiReadinessProvider>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(LocalAiServiceConstants.ReadinessTimeoutSeconds);
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<DocumentProcessingWorker>();
        await context.AddBackgroundWorkerAsync<AssistantAnswerWorker>();
        await context.AddBackgroundWorkerAsync<DocumentRetentionWorker>();
        await context.AddBackgroundWorkerAsync<NotificationRetentionWorker>();
        await context.AddBackgroundWorkerAsync<ObligationReminderWorker>();
    }
}
