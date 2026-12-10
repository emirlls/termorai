using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Termorai.Extensions;

/// <summary>Lists stored as JSON text columns (job skills, profile preferences).</summary>
public static class JsonListSerializer
{
    /// <summary>Stores a list trimmed and without blank or duplicate (case-insensitive) values.</summary>
    public static string SerializeTexts(IEnumerable<string>? values)
    {
        var normalized = (values ?? [])
            .Select(value => value.TrimToNull())
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return JsonSerializer.Serialize(normalized, JsonSerializerOptionsProvider.Web);
    }

    public static string SerializeEnums<TEnum>(IEnumerable<TEnum>? values) where TEnum : struct, Enum
    {
        return JsonSerializer.Serialize((values ?? []).Distinct().ToArray(), JsonSerializerOptionsProvider.Web);
    }

    public static IReadOnlyList<T> Deserialize<T>(string json)
    {
        return JsonSerializer.Deserialize<T[]>(json, JsonSerializerOptionsProvider.Web) ?? [];
    }
}
