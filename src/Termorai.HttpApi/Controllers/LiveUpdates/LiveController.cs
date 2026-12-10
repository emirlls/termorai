using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.LiveUpdates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Termorai.Controllers.LiveUpdates;

/// <summary>
/// A long-lived stream of the current user's live events (server-sent events). The client reads it with fetch, so
/// the token stays in the Authorization header. Long-lived: no audit entry and no unit of work.
/// </summary>
[Authorize]
[DisableAuditing]
[UnitOfWork(IsDisabled = true)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class LiveController : TermoraiController
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(LiveUpdateConstants.HeartbeatSeconds);

    private readonly ILiveEventSource _liveEventSource;

    public LiveController(ILiveEventSource liveEventSource)
    {
        _liveEventSource = liveEventSource;
    }

    [HttpGet("live")]
    public async Task StreamAsync()
    {
        var aborted = HttpContext.RequestAborted;
        Response.ContentType = LiveUpdateConstants.ContentType;
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        using var subscription = _liveEventSource.Subscribe(CurrentUser.GetId());
        try
        {
            await WriteAsync(LiveEventFormatter.Heartbeat, aborted);
            while (await NextAsync(subscription, aborted) is { } text)
            {
                await WriteAsync(text, aborted);
            }

            // Only the hub closes a subscription while it is read: a newer connection of this user replaced it.
            await WriteAsync(LiveEventFormatter.Replaced, aborted);
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested)
        {
            // The browser closed the connection.
        }
    }

    /// <returns>The next text to send: queued events, or a heartbeat after a quiet interval; <c>null</c> once the subscription was closed.</returns>
    private static async Task<string?> NextAsync(LiveSubscription subscription, CancellationToken aborted)
    {
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(aborted);
        quiet.CancelAfter(HeartbeatInterval);
        try
        {
            if (!await subscription.Reader.WaitToReadAsync(quiet.Token))
            {
                return null;
            }
        }
        catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
        {
            return LiveEventFormatter.Heartbeat;
        }

        var text = string.Empty;
        while (subscription.Reader.TryRead(out var liveEvent))
        {
            text += LiveEventFormatter.Format(liveEvent);
        }

        return text;
    }

    private async Task WriteAsync(string text, CancellationToken cancellationToken)
    {
        await Response.WriteAsync(text, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
