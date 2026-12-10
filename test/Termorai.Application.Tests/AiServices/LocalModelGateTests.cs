using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Enums;
using Shouldly;
using Xunit;

namespace Termorai.AiServices;

public class LocalModelGateTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task A_second_caller_waits_until_the_first_leaves()
    {
        var gate = new LocalModelGate();
        var first = await gate.EnterAsync(LocalModelPriority.Background);

        var second = gate.EnterAsync(LocalModelPriority.Background);
        second.IsCompleted.ShouldBeFalse();

        await first.DisposeAsync();
        await using var entered = await second.WaitAsync(Wait);
    }

    [Fact]
    public async Task Disposing_a_slot_twice_releases_once()
    {
        var gate = new LocalModelGate();
        var slot = await gate.EnterAsync(LocalModelPriority.Background);
        await slot.DisposeAsync();
        await slot.DisposeAsync();

        await using var first = await gate.EnterAsync(LocalModelPriority.Background).WaitAsync(Wait);
        gate.EnterAsync(LocalModelPriority.Background).IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task Interactive_work_enters_before_background_work_that_waited_longer()
    {
        var gate = new LocalModelGate();
        var running = await gate.EnterAsync(LocalModelPriority.Background);
        var background = gate.EnterAsync(LocalModelPriority.Background);
        var interactive = gate.EnterAsync(LocalModelPriority.Interactive);

        await running.DisposeAsync();

        var first = await interactive.WaitAsync(Wait);
        background.IsCompleted.ShouldBeFalse();
        await first.DisposeAsync();
        await using var second = await background.WaitAsync(Wait);
    }

    [Fact]
    public async Task Work_of_the_same_priority_enters_in_arrival_order()
    {
        var gate = new LocalModelGate();
        var running = await gate.EnterAsync(LocalModelPriority.Interactive);
        var earlier = gate.EnterAsync(LocalModelPriority.Interactive);
        var later = gate.EnterAsync(LocalModelPriority.Interactive);

        await running.DisposeAsync();

        await using var first = await earlier.WaitAsync(Wait);
        later.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task A_cancelled_waiter_leaves_the_queue()
    {
        var gate = new LocalModelGate();
        var running = await gate.EnterAsync(LocalModelPriority.Background);
        using var cancellation = new CancellationTokenSource();
        var cancelled = gate.EnterAsync(LocalModelPriority.Interactive, cancellation.Token);
        var next = gate.EnterAsync(LocalModelPriority.Background);

        await cancellation.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => cancelled.WaitAsync(Wait));
        await running.DisposeAsync();

        await using var entered = await next.WaitAsync(Wait);
    }
}
