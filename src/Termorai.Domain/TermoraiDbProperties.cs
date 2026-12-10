using Termorai.Constants;

namespace Termorai;

public static class TermoraiDbProperties
{
    public static string DbTablePrefix { get; set; } = string.Empty;

    public static string? DbSchema { get; set; } = DatabaseConstants.SchemaName;

    public const string ConnectionStringName = DatabaseConstants.ConnectionStringName;
}
