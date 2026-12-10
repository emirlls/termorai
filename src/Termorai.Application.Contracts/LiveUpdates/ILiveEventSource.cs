using System;

namespace Termorai.LiveUpdates;

/// <summary>Live events of one user, for an open connection of theirs.</summary>
public interface ILiveEventSource
{
    LiveSubscription Subscribe(Guid userId);
}
