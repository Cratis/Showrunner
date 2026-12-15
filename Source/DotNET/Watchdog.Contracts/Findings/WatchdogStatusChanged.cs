// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Findings;

/// <summary>
/// The watchdog itself changed state. It is published on the change and never on a schedule: a watchdog that is working says nothing.
/// Silence is something the operator notices from the job's last completed run, not from a heartbeat, so a quiet and healthy environment
/// adds no events.
/// </summary>
/// <param name="Watchdog">The name of the watchdog.</param>
/// <param name="Status">The new state: <c>Healthy</c>, <c>Failing</c> (the last run did not complete) or <c>Silent</c> (no run has completed for three intervals).</param>
/// <param name="Reason">A short reason, redacted and bounded in length.</param>
/// <param name="At">When the operator saw the change.</param>
[EventType]
[Public]
[Audience]
public record WatchdogStatusChanged(string Watchdog, string Status, string Reason, DateTimeOffset At);
