// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.given;

/// <summary>
/// The system clock, with timers that go off only when a spec says so.
/// </summary>
public class an_expiring_clock : TimeProvider
{
    readonly List<Action> _timers = [];

    /// <summary>Lets every timer go off.</summary>
    public void Expire()
    {
        foreach (var timer in _timers.ToArray())
        {
            timer();
        }
    }

    /// <inheritdoc/>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        void GoOff() => callback(state);
        _timers.Add(GoOff);
        return new timer(() => _timers.Remove(GoOff));
    }

    sealed class timer(Action stop) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose() => stop();

        public ValueTask DisposeAsync()
        {
            stop();
            return ValueTask.CompletedTask;
        }
    }
}
#endif
