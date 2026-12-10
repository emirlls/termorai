using System;
using System.Threading;
using System.Threading.Channels;

namespace Termorai.LiveUpdates;

/// <summary>One open connection's events. Disposing it ends the subscription; a completed reader means it was closed.</summary>
public sealed class LiveSubscription : IDisposable
{
    private Action? _unsubscribe;

    public LiveSubscription(ChannelReader<LiveEventDto> reader, Action unsubscribe)
    {
        Reader = reader;
        _unsubscribe = unsubscribe;
    }

    public ChannelReader<LiveEventDto> Reader { get; }

    public void Dispose()
    {
        Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }
}
