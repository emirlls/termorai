using System;
using System.Collections.Generic;
using System.Threading.Channels;
using Termorai.Constants;
using Volo.Abp.DependencyInjection;

namespace Termorai.LiveUpdates;

/// <summary>
/// Hands live events to the open connections of their user, in memory. Publishing never waits: a connection that
/// falls behind loses its oldest events. Assumes one API instance (a scaled-out API needs a shared bus behind this).
/// </summary>
[ExposeServices(typeof(LiveEventHub), typeof(ILiveEventSource))]
public sealed class LiveEventHub : ILiveEventSource, ISingletonDependency
{
    private readonly Dictionary<Guid, List<Channel<LiveEventDto>>> _connections = new();
    private readonly object _lock = new();

    public LiveSubscription Subscribe(Guid userId)
    {
        var channel = Channel.CreateBounded<LiveEventDto>(new BoundedChannelOptions(LiveUpdateConstants.ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });

        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var channels))
            {
                channels = [];
                _connections[userId] = channels;
            }

            channels.Add(channel);
            if (channels.Count > LiveUpdateConstants.MaxConnectionsPerUser)
            {
                channels[0].Writer.TryComplete();
                channels.RemoveAt(0);
            }
        }

        return new LiveSubscription(channel.Reader, () => Unsubscribe(userId, channel));
    }

    public void Publish(Guid userId, LiveEventDto liveEvent)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var channels))
            {
                return;
            }

            foreach (var channel in channels)
            {
                channel.Writer.TryWrite(liveEvent);
            }
        }
    }

    private void Unsubscribe(Guid userId, Channel<LiveEventDto> channel)
    {
        channel.Writer.TryComplete();
        lock (_lock)
        {
            if (_connections.TryGetValue(userId, out var channels) && channels.Remove(channel) && channels.Count == 0)
            {
                _connections.Remove(userId);
            }
        }
    }
}
