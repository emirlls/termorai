using System;
using Termorai.Controllers.LiveUpdates;
using Termorai.Enums;
using Shouldly;
using Xunit;

namespace Termorai.LiveUpdates;

public class LiveEventFormatterTests
{
    [Fact]
    public void Formatter_writes_one_sse_event_with_camel_case_data()
    {
        var subjectId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var text = LiveEventFormatter.Format(new LiveEventDto(LiveEventKind.AssistantAnswer, subjectId, "Hizmet", true, null, null));

        text.ShouldBe("event: work-finished\ndata: {\"kind\":1,\"subjectId\":\"11111111-1111-1111-1111-111111111111\",\"subject\":\"Hizmet\",\"succeeded\":true,\"failureCode\":null,\"tenantId\":null}\n\n");
        LiveEventFormatter.Heartbeat.ShouldBe(": ping\n\n");
    }

    [Fact]
    public void A_replaced_connection_is_told_not_to_reconnect()
    {
        LiveEventFormatter.Replaced.ShouldBe("event: replaced\ndata: {}\n\n");
    }
}
