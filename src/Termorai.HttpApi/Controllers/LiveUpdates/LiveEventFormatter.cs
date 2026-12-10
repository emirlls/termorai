using System.Text.Json;
using Termorai.Constants;
using Termorai.LiveUpdates;

namespace Termorai.Controllers.LiveUpdates;

/// <summary>Server-sent events text of the live stream.</summary>
public static class LiveEventFormatter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>A comment line: it keeps the connection busy and is ignored by the client.</summary>
    public const string Heartbeat = ": ping\n\n";

    /// <summary>The last text of a connection that a newer one replaced (over the per-user limit).</summary>
    public const string Replaced = $"event: {LiveUpdateConstants.ReplacedEventName}\ndata: {{}}\n\n";

    public static string Format(LiveEventDto liveEvent)
    {
        return $"event: {LiveUpdateConstants.EventName}\ndata: {JsonSerializer.Serialize(liveEvent, JsonOptions)}\n\n";
    }
}
