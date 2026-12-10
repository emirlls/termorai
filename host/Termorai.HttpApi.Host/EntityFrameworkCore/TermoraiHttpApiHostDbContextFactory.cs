using System;
using System.IO;
using Termorai.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Termorai.EntityFrameworkCore;

/// <summary>Used by <c>dotnet ef</c> only. The connection string comes from configuration or <c>ConnectionStrings__Default</c>.</summary>
public class TermoraiHttpApiHostDbContextFactory : IDesignTimeDbContextFactory<TermoraiHttpApiHostDbContext>
{
    public TermoraiHttpApiHostDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var connectionString = configuration.GetConnectionString(TermoraiDbProperties.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set ConnectionStrings__Default before creating or applying migrations.");
        }

        var builder = new DbContextOptionsBuilder<TermoraiHttpApiHostDbContext>()
            .UseNpgsql(connectionString, npgsql =>
            {
                // Pinned to "public": with the default search_path ("$user", public) and a database user named like the
                // termorai schema, an unqualified history table moves into that schema once it exists and every
                // restart would re-run the migrations.
                npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema);
                npgsql.UseVector();
            });

        return new TermoraiHttpApiHostDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}
