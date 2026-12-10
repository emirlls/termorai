using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Termorai.Account;
using Termorai.AiServices;
using Termorai.Constants;
using Termorai.Emailing;
using Termorai.EntityFrameworkCore;
using Termorai.HealthChecks;
using Termorai.MultiTenancy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Extensions.DependencyInjection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.Emailing;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.Identity;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.HttpApi;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.PermissionManagement.OpenIddict;
using Volo.Abp.Security.Claims;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.Swashbuckle;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Volo.Abp.Timing;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;

namespace Termorai;

[DependsOn(
    typeof(TermoraiApplicationModule),
    typeof(TermoraiEntityFrameworkCoreModule),
    typeof(TermoraiHttpApiModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpAccountHttpApiModule),
    typeof(AbpIdentityAspNetCoreModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictAspNetCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    // Platform administration: users, roles, tenants (workspaces) and permission grants,
    // protected by the ABP permissions that only the admin role holds.
    typeof(AbpIdentityApplicationModule),
    typeof(AbpIdentityHttpApiModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpPermissionManagementHttpApiModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpPermissionManagementDomainOpenIddictModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpTenantManagementHttpApiModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule)
)]
public class TermoraiHttpApiHostModule : AbpModule
{
    private const string LiveHealthPath = "/health";
    private const string ReadyHealthPath = "/health/ready";
    private const string DatabaseHealthCheckName = "database";
    private const string ApplicationName = "Termorai";

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        PreConfigure<OpenIddictBuilder>(builder =>
        {
            builder.AddValidation(options =>
            {
                options.AddAudiences(AuthConstants.Audience);
                options.UseLocalServer();
                options.UseAspNetCore();
            });
        });

        PreConfigure<OpenIddictServerBuilder>(builder =>
        {
            builder.SetAccessTokenLifetime(TimeSpan.FromHours(1));
            builder.SetRefreshTokenLifetime(TimeSpan.FromDays(14));

            // Behind the reverse proxy the request URL is not the public one; issue tokens for the public address.
            var authority = configuration["AuthServer:Authority"];
            if (!string.IsNullOrWhiteSpace(authority))
            {
                builder.SetIssuer(new Uri(authority));
            }
        });

        if (!configuration.GetValue("AuthServer:UseDevelopmentCertificate", true))
        {
            PreConfigure<AbpOpenIddictAspNetCoreOptions>(options =>
            {
                options.AddDevelopmentEncryptionAndSigningCertificate = false;
            });

            PreConfigure<OpenIddictServerBuilder>(builder =>
            {
                builder.AddProductionEncryptionAndSigningCertificate(
                    configuration["AuthServer:CertificatePath"]!,
                    configuration["AuthServer:CertificatePassPhrase"]!);
            });
        }
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
        // Signed-in users pick their workspace with the __tenant header, checked against their memberships.
        Configure<AbpTenantResolveOptions>(options =>
        {
            var index = options.TenantResolvers.FindIndex(r => r is CurrentUserTenantResolveContributor);
            options.TenantResolvers[index] = new WorkspaceMemberTenantResolveContributor();
        });
        // Claims that can change during a session (e.g. a confirmed email, a new name) are read from the user, not
        // from the token issued at sign-in; the cache behind them is cleared whenever the user changes.
        Configure<AbpClaimsPrincipalFactoryOptions>(options => options.IsDynamicClaimsEnabled = true);
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });

        // No list endpoint needs more than a page of 100; larger requests are rejected instead of loading thousands of rows.
        LimitedResultRequestDto.MaxMaxResultCount = PagingConstants.MaxPageSize;

        ConfigureDatabase(context);
        ConfigureAuthentication(context, configuration);
        ConfigureForwardedHeaders(context, configuration);
        ConfigureBlobStoring(configuration);
        ConfigureDataProtection(context, configuration);
        ConfigureSwagger(context);
        ConfigureCors(context, configuration);
        ConfigureHealthChecks(context);
        ConfigureAuditing();
        ConfigureEmailing(context, configuration);
    }

    private static void ConfigureDatabase(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TermoraiHttpApiHostDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.Configure<AbpDbContextOptions>(options => options.UseNpgsql(npgsql =>
        {
            // Pinned to "public": with the default search_path ("$user", public) and a database user named like the
            // termorai schema, an unqualified history table moves into that schema once it exists and every
            // restart would re-run the migrations.
            npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema);
            npgsql.UseVector();
        }));
    }

    private static void ConfigureAuthentication(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.ForwardIdentityAuthenticationForBearer(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        if (!configuration.GetValue<bool>("AuthServer:RequireHttpsMetadata"))
        {
            context.Services.Configure<OpenIddictServerAspNetCoreOptions>(options =>
            {
                options.DisableTransportSecurityRequirement = true;
            });
        }
    }

    /// <summary>
    /// In production TLS ends at the reverse proxy, which talks to the API over plain HTTP on the loopback interface.
    /// Reading X-Forwarded-Proto/For lets the API see the original HTTPS request and the real client address.
    /// </summary>
    private static void ConfigureForwardedHeaders(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("App:BehindReverseProxy"))
        {
            return;
        }

        context.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    /// <summary>
    /// Password-reset and e-mail confirmation tokens are protected with these keys; on the server they live in a
    /// mounted directory so a container restart or redeploy does not invalidate the links already sent.
    /// </summary>
    private static void ConfigureDataProtection(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var dataProtection = context.Services.AddDataProtection().SetApplicationName("Termorai");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }
    }

    /// <summary>Contract files and their extracted page text live in a mounted directory of the single VDS.</summary>
    private void ConfigureBlobStoring(IConfiguration configuration)
    {
        var basePath = configuration["BlobStoring:FileSystemPath"];
        if (string.IsNullOrWhiteSpace(basePath))
        {
            basePath = Path.Combine(AppContext.BaseDirectory, "data", "blobs");
        }

        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.ConfigureDefault(container =>
            {
                container.UseFileSystem(fileSystem => fileSystem.BasePath = basePath);
            });
        });
    }

    private static void ConfigureSwagger(ServiceConfigurationContext context)
    {
        const string securitySchemeName = "oauth2";

        context.Services.AddAbpSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Termorai API", Version = "v1" });
            options.DocInclusionPredicate((_, description) => !description.RelativePath!.StartsWith("api/abp/"));
            options.CustomSchemaIds(type => type.FullName);

            options.AddSecurityDefinition(securitySchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Log in with your user name / e-mail and password.",
                Flows = new OpenApiOAuthFlows
                {
                    Password = new OpenApiOAuthFlow
                    {
                        TokenUrl = new Uri("/connect/token", UriKind.Relative),
                        Scopes = new Dictionary<string, string> { [AuthConstants.Scope] = "Termorai API" }
                    }
                }
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                { new OpenApiSecuritySchemeReference(securitySchemeName, document), [AuthConstants.Scope] }
            });

            foreach (var xmlFile in Directory.GetFiles(AppContext.BaseDirectory, "Termorai.*.xml"))
            {
                options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
            }
        });
    }

    /// <summary>Exact origins only; the client authenticates with a bearer header, so credentials stay disallowed.</summary>
    private static void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder
                    .WithOrigins(
                        configuration["App:CorsOrigins"]?
                            .Split(",", StringSplitOptions.RemoveEmptyEntries)
                            .Select(origin => origin.Trim().RemovePostFix("/"))
                            .ToArray() ?? [])
                    .WithAbpExposedHeaders()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    // Browsers then skip the OPTIONS check before each call (Chrome caps this at two hours).
                    .SetPreflightMaxAge(TimeSpan.FromSeconds(CorsConstants.PreflightMaxAgeSeconds));
            });
        });
    }

    /// <summary>
    /// <c>/health</c> (liveness, container health check): the database. <c>/health/ready</c> adds the local AI
    /// service, which may be down while the model is pulled; AI work then simply waits in the queue.
    /// </summary>
    private static void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(LocalAiHealthCheck.HttpClientName, client =>
            client.Timeout = TimeSpan.FromSeconds(LocalAiServiceConstants.ReadinessTimeoutSeconds));

        context.Services
            .AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>(DatabaseHealthCheckName)
            .AddCheck<LocalAiHealthCheck>(LocalAiServiceConstants.HealthCheckName, tags: [LocalAiServiceConstants.ReadinessTag]);
    }

    /// <summary>
    /// The password-reset and e-mail confirmation requests carry their secret token in the body, and so does accepting a
    /// workspace invitation.
    /// Audit entries are written to the log (there is no audit store), so these requests are left out rather than
    /// copying working links into log files.
    /// </summary>
    private void ConfigureAuditing()
    {
        Configure<AbpAspNetCoreAuditingOptions>(options =>
        {
            options.IgnoredUrls.Add("/api/account/verify-password-reset-token");
            options.IgnoredUrls.Add("/api/account/reset-password");
            options.IgnoredUrls.Add("/api/account/confirm-email");
            options.IgnoredUrls.Add($"/{TermoraiRemoteServiceConsts.RoutePrefix}/workspace-invitations/accept");
        });
    }

    /// <summary>
    /// Password-reset and e-mail confirmation mails link to the web client (App:ClientUrl) and use the templates in Emailing/Templates. SMTP
    /// itself (Resend) is configured through the Abp.Mailing.* settings (Settings__ environment variables on the
    /// server); debug builds log mails instead of sending them.
    /// </summary>
    private void ConfigureEmailing(ServiceConfigurationContext context, IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            var app = options.Applications[ApplicationName];
            app.RootUrl = configuration["App:ClientUrl"];
            app.Urls[AccountUrlNames.PasswordReset] = "reset-password";
            app.Urls[TermoraiAccountEmailer.EmailConfirmationUrlName] = "confirm-email";
        });

        Configure<AbpVirtualFileSystemOptions>(options => options.FileSets.AddEmbedded<TermoraiHttpApiHostModule>(ApplicationName));

        // A reset link is a password substitute in an inbox; it should not stay valid for ABP's default of a day.
        Configure<AbpPasswordResetTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));
        // A confirmation link only proves ownership of the address, so a new user gets a whole day for it.
        Configure<AbpEmailConfirmationTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));
        Configure<MailSendLimitOptions>(configuration.GetSection("Mail"));

#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();
        var configuration = context.GetConfiguration();

        if (configuration.GetValue<bool>("App:BehindReverseProxy"))
        {
            app.UseForwardedHeaders();
        }

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();
        app.UseCorrelationId();
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();
        app.UseMultiTenancy();
        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseAuthorization();

        // The API reference is a development aid; production does not advertise its surface.
        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Termorai API");
                options.OAuthClientId(configuration[AuthConstants.SwaggerClientIdKey] ?? AuthConstants.DefaultSwaggerClientId);
                options.OAuthScopes(AuthConstants.Scope, "offline_access");
            });
        }

        app.UseAuditing();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapHealthChecks(LiveHealthPath, new HealthCheckOptions
            {
                Predicate = registration => !registration.Tags.Contains(LocalAiServiceConstants.ReadinessTag)
            });
            endpoints.MapHealthChecks(ReadyHealthPath);
        });
    }
}
