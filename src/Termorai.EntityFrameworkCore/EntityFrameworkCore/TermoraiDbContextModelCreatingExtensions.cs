using Termorai.Extensions;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;

namespace Termorai.EntityFrameworkCore;

public static class TermoraiDbContextModelCreatingExtensions
{
    /// <summary>
    /// Maps the module's entities. Call it from any DbContext that hosts the module (the module's own
    /// context, a host's migrations context ...) to get an identical model everywhere.
    /// </summary>
    public static void ConfigureTermorai(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.ApplyConfigurationsFromAssembly(typeof(TermoraiDbContext).Assembly);
        builder.ApplySnakeCaseNaming(TermoraiDbProperties.DbSchema);
    }
}
