using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Termorai.Extensions;

/// <summary>Shared serializer settings for the JSON stored in the database and exchanged with the AI service.</summary>
public static class JsonSerializerOptionsProvider
{
    /// <summary>
    /// Letters of every script are written as they are (HTML-sensitive characters are still escaped), so Turkish text
    /// is not six times longer as <c>\uXXXX</c> and stays within the stored length limits.
    /// </summary>
    public static JsonSerializerOptions Web { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };
}
