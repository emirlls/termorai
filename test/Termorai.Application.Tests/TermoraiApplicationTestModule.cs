using System;
using Termorai.Access;
using Termorai.AiServices;
using Termorai.Blobs;
using Termorai.EntityFrameworkCore;
using Termorai.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.BlobStoring;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.TenantManagement;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Termorai;

/// <summary>
/// The real application and EF Core layers on an in-memory SQLite database. The local AI service is replaced by
/// scriptable fakes, so the processing, retry and answer flows run without a model.
/// </summary>
[DependsOn(
    typeof(TermoraiApplicationModule),
    typeof(TermoraiEntityFrameworkCoreModule),
    typeof(TermoraiTestBaseModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
)]
public class TermoraiApplicationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.ConfigureDefault(container => container.ProviderType = typeof(InMemoryBlobProvider));
        });

        // Permission and tenant tables live in the host database, which these tests do not create.
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        context.Services.Replace(ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>());
        context.Services.AddAlwaysDisableUnitOfWorkTransaction();

        context.Services.Replace(ServiceDescriptor.Singleton<IDocumentTextExtractor>(provider =>
            provider.GetRequiredService<FakeDocumentTextExtractor>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IEmbeddingProvider>(provider =>
            provider.GetRequiredService<FakeEmbeddingProvider>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IContractExtractionProvider>(provider =>
            provider.GetRequiredService<FakeContractExtractionProvider>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IAssistantProvider>(provider =>
            provider.GetRequiredService<FakeAssistantProvider>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IAiReadinessProvider>(provider =>
            provider.GetRequiredService<FakeAiReadinessProvider>()));
        context.Services.Replace(ServiceDescriptor.Transient<IUserLookup>(provider =>
            provider.GetRequiredService<FakeUserLookup>()));
        context.Services.Replace(ServiceDescriptor.Transient<IWorkspacePermissionSynchronizer>(provider =>
            provider.GetRequiredService<FakeWorkspacePermissionStore>()));
        context.Services.Replace(ServiceDescriptor.Transient<IPermissionChecker, TestPermissionChecker>());
        // Only constructor-injected by services under test that never reach them here (tenants and users are in the host database).
        context.Services.TryAddSingleton(_ => Substitute.For<ITenantRepository>());
        context.Services.TryAddSingleton(_ => Substitute.For<IIdentityUserRepository>());

        var connection = CreateDatabaseAndGetConnection();
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(configurationContext => configurationContext.DbContextOptions.UseSqlite(connection));
        });
    }

    private static SqliteConnection CreateDatabaseAndGetConnection()
    {
        var connection = new AbpUnitTestSqliteConnection("Data Source=:memory:");
        connection.Open();

        new TermoraiDbContext(new DbContextOptionsBuilder<TermoraiDbContext>().UseSqlite(connection).Options)
            .GetService<IRelationalDatabaseCreator>()
            .CreateTables();

        return connection;
    }
}
