using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Enums;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

/// <summary>
/// The local chat model answers one request at a time. Jobs that use it enter this gate first, so a job waits here
/// (still pending) instead of waiting inside the model's queue, where the wait would count against its timeout.
/// When the model is free, interactive work waiting goes first, then background work, each in arrival order;
/// running work is never interrupted. Assumes one API instance; embedding calls do not pass through it.
/// </summary>
public sealed class LocalModelGate : ISingletonDependency
{
    private readonly object _lock = new();
    private readonly LinkedList<TaskCompletionSource> _interactive = new();
    private readonly LinkedList<TaskCompletionSource> _background = new();
    private bool _busy;

    public async Task<IAsyncDisposable> EnterAsync(LocalModelPriority priority, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LinkedListNode<TaskCompletionSource> waiter;
        lock (_lock)
        {
            if (!_busy)
            {
                _busy = true;
                return new Slot(this);
            }

            waiter = QueueOf(priority).AddLast(new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        }

        await using (cancellationToken.Register(() => Cancel(waiter)))
        {
            await waiter.Value.Task;
        }

        return new Slot(this);
    }

    private LinkedList<TaskCompletionSource> QueueOf(LocalModelPriority priority)
    {
        return priority == LocalModelPriority.Interactive ? _interactive : _background;
    }

    /// <summary>A waiter still queued leaves; one that was already handed the model keeps it and releases it itself.</summary>
    private void Cancel(LinkedListNode<TaskCompletionSource> waiter)
    {
        lock (_lock)
        {
            if (waiter.List is null)
            {
                return;
            }

            waiter.List.Remove(waiter);
        }

        waiter.Value.TrySetCanceled();
    }

    /// <summary>Hands the model straight to the next waiter, so no newcomer can slip in between.</summary>
    private void Release()
    {
        lock (_lock)
        {
            var queue = _interactive.Count > 0 ? _interactive : _background;
            if (queue.First is not { } next)
            {
                _busy = false;
                return;
            }

            queue.RemoveFirst();
            next.Value.TrySetResult();
        }
    }

    private sealed class Slot : IAsyncDisposable
    {
        private LocalModelGate? _gate;

        public Slot(LocalModelGate gate)
        {
            _gate = gate;
        }

        public ValueTask DisposeAsync()
        {
            Interlocked.Exchange(ref _gate, null)?.Release();
            return ValueTask.CompletedTask;
        }
    }
}
