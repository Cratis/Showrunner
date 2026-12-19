// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Reflection;
using Cratis.Chronicle.EventSequences;

namespace Cratis.Showrunner.Herald.given;

/// <summary>
/// An event log that forwards to another and holds every reader of an event source's history until a given number of
/// readers have read it, so that concurrent deliveries all decide from the same history.
/// </summary>
public class EventLogReadBarrier : DispatchProxy
{
    IEventLog _inner = default!;
    Barrier _barrier = default!;

    /// <summary>
    /// Creates an event log that holds readers until <paramref name="readers"/> of them have read.
    /// </summary>
    /// <param name="inner">The event log to forward to.</param>
    /// <param name="readers">How many readers to wait for.</param>
    /// <returns>The <see cref="IEventLog"/>.</returns>
    public static IEventLog Over(IEventLog inner, int readers)
    {
        var log = Create<IEventLog, EventLogReadBarrier>();
        var proxy = (EventLogReadBarrier)(object)log;
        proxy._inner = inner;
        proxy._barrier = new Barrier(readers);
        return log;
    }

    /// <inheritdoc/>
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var result = targetMethod!.Invoke(_inner, args);
        if (targetMethod.Name != nameof(IEventSequence.GetForEventSourceIdAndEventTypes) || result is not Task task)
        {
            return result;
        }

        task.GetAwaiter().GetResult();
        _barrier.SignalAndWait(TimeSpan.FromSeconds(10));
        return result;
    }
}
#endif
