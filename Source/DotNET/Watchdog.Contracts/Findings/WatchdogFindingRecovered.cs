// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Findings;

/// <summary>
/// A finding is no longer there: the checks ran and did not report it. This closes the finding a reader opened from
/// <see cref="WatchdogFindingRaised"/>, which a webhook cannot do.
/// </summary>
/// <param name="Watchdog">The name of the watchdog.</param>
/// <param name="Key">The key of the finding that ended.</param>
/// <param name="FirstSeen">When the finding that ended was first seen, which tells a recurrence from the same finding.</param>
/// <param name="RecoveredAt">When the watchdog saw that it was gone.</param>
[EventType]
[Public]
[Audience]
public record WatchdogFindingRecovered(string Watchdog, string Key, DateTimeOffset FirstSeen, DateTimeOffset RecoveredAt);
