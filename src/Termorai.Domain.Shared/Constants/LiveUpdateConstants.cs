namespace Termorai.Constants;

public static class LiveUpdateConstants
{
    /// <summary>A comment line every so often keeps proxies (Cloudflare closes idle streams after 100 s) from closing the stream.</summary>
    public const int HeartbeatSeconds = 25;
    public const int MaxConnectionsPerUser = 5;

    /// <summary>Events a slow connection may fall behind by; older ones are dropped (the client reloads anyway).</summary>
    public const int ChannelCapacity = 32;

    public const string EventName = "work-finished";

    /// <summary>Sent when a newer connection of the same user took this one's place: the client must not reconnect.</summary>
    public const string ReplacedEventName = "replaced";
    public const string ContentType = "text/event-stream";
}
