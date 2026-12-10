using System;
using System.Threading.Tasks;
using Termorai.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Termorai;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var logConfiguration = new LoggerConfiguration()
#if DEBUG
            .MinimumLevel.Debug()
#else
            .MinimumLevel.Information()
#endif
            .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Async(c => c.Console());

        // In a container Docker collects and rotates the console output; a file would only grow inside the container.
        if (!string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
        {
            logConfiguration.WriteTo.Async(c => c.File("Logs/logs.txt", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));
        }

        Log.Logger = logConfiguration.CreateLogger();

        try
        {
            Log.Information("Starting Termorai web host.");
            var builder = WebApplication.CreateBuilder(args);
            builder.Host.AddAppSettingsSecretsJson()
                .UseAutofac()
                .UseSerilog();
            await builder.AddApplicationAsync<TermoraiHttpApiHostModule>();

            var app = builder.Build();
            var migrateOnStartup = app.Configuration.GetValue<bool>("Database:MigrateOnStartup");
            var migrator = app.Services.GetRequiredService<TermoraiDatabaseMigrator>();

            if (migrateOnStartup)
            {
                await migrator.MigrateSchemaAsync();
            }

            await app.InitializeApplicationAsync();

            if (migrateOnStartup)
            {
                await migrator.SeedAsync();
            }

            await app.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            if (ex is HostAbortedException)
            {
                throw;
            }

            Log.Fatal(ex, "Host terminated unexpectedly!");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
