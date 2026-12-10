using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Repositories.Notifications;
using Shouldly;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Uow;
using Xunit;

namespace Termorai.LiveUpdates;

public class LiveEventHubTests : TermoraiApplicationTestBase
{
    private static readonly Guid Ayse = Guid.NewGuid();
    private static readonly Guid Mehmet = Guid.NewGuid();

    private static LiveEventDto Event(Guid? subjectId = null) =>
        new(LiveEventKind.DocumentProcessing, subjectId ?? Guid.NewGuid(), null, true, null, null);

    private static List<LiveEventDto> Drain(LiveSubscription subscription)
    {
        var events = new List<LiveEventDto>();
        while (subscription.Reader.TryRead(out var liveEvent))
        {
            events.Add(liveEvent);
        }

        return events;
    }

    [Fact]
    public void Events_reach_only_their_user()
    {
        var hub = new LiveEventHub();
        using var ayse = hub.Subscribe(Ayse);
        using var mehmet = hub.Subscribe(Mehmet);
        var sent = Event();

        hub.Publish(Ayse, sent);

        Drain(ayse).ShouldBe([sent]);
        Drain(mehmet).ShouldBeEmpty();
    }

    [Fact]
    public void A_disposed_subscription_receives_nothing()
    {
        var hub = new LiveEventHub();
        var subscription = hub.Subscribe(Ayse);
        subscription.Dispose();

        hub.Publish(Ayse, Event());

        Drain(subscription).ShouldBeEmpty();
        subscription.Reader.Completion.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public void Publish_never_blocks_on_a_full_subscriber()
    {
        var hub = new LiveEventHub();
        using var subscription = hub.Subscribe(Ayse);
        var sent = new List<LiveEventDto>();

        for (var i = 0; i < LiveUpdateConstants.ChannelCapacity + 8; i++)
        {
            var liveEvent = Event();
            sent.Add(liveEvent);
            hub.Publish(Ayse, liveEvent);
        }

        Drain(subscription).ShouldBe(sent[8..]);
    }

    [Fact]
    public void A_connection_over_the_limit_closes_the_oldest()
    {
        var hub = new LiveEventHub();
        var subscriptions = new List<LiveSubscription>();
        for (var i = 0; i <= LiveUpdateConstants.MaxConnectionsPerUser; i++)
        {
            subscriptions.Add(hub.Subscribe(Ayse));
        }

        subscriptions[0].Reader.Completion.IsCompleted.ShouldBeTrue();
        subscriptions[1].Reader.Completion.IsCompleted.ShouldBeFalse();
        hub.Publish(Ayse, Event());
        Drain(subscriptions[^1]).Count.ShouldBe(1);
    }

    [Fact]
    public async Task The_publisher_waits_for_the_commit()
    {
        var hub = GetRequiredService<LiveEventHub>();
        GetRequiredService<ILiveEventSource>().ShouldBeSameAs(hub);
        using var subscription = hub.Subscribe(Ayse);
        var subjectId = Guid.NewGuid();

        using (var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<ILocalEventBus>().PublishAsync(
                new WorkFinishedEto(Ayse, null, LiveEventKind.DocumentProcessing, subjectId, "Hizmet sözleşmesi", false, "Termorai:LocalAiService:003"));
            Drain(subscription).ShouldBeEmpty();
            await unitOfWork.CompleteAsync();
        }

        Drain(subscription).ShouldBe([new LiveEventDto(LiveEventKind.DocumentProcessing, subjectId, "Hizmet sözleşmesi", false, "Termorai:LocalAiService:003", null)]);
    }

    [Fact]
    public async Task A_rolled_back_unit_of_work_sends_nothing_and_stores_no_notification()
    {
        using var subscription = GetRequiredService<ILiveEventSource>().Subscribe(Ayse);

        using (GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<ILocalEventBus>().PublishAsync(
                new WorkFinishedEto(Ayse, null, LiveEventKind.DocumentProcessing, Guid.NewGuid(), "Hizmet sözleşmesi", true, null));
        }

        Drain(subscription).ShouldBeEmpty();
        (await WithUnitOfWorkAsync(() => GetRequiredService<INotificationRepository>().GetCountAsync())).ShouldBe(0);
    }
}
