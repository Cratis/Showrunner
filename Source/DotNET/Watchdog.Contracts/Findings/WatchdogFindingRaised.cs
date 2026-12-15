// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Findings;

/// <summary>
/// A check of the watchdog found something wrong. It is published when a finding appears and again when its severity changes, never
/// on every run: a finding that stays open is silence, and it ends with <see cref="WatchdogFindingRecovered"/>.
/// </summary>
/// <param name="Watchdog">The name of the watchdog that found it.</param>
/// <param name="Key">The stable key of the finding, such as <c>pod:shop/web:CrashLoopBackOff</c>. The same problem always has the same key.</param>
/// <param name="Severity">How bad it is: <c>Information</c>, <c>Warning</c> or <c>Critical</c>.</param>
/// <param name="Summary">What was found, redacted of URLs and credentials and bounded in length. It holds no event content and no personal data.</param>
/// <param name="FirstSeen">When the finding was first seen, which is also when it was opened.</param>
[EventType]
[Public]
[Audience]
public record WatchdogFindingRaised(string Watchdog, string Key, string Severity, string Summary, DateTimeOffset FirstSeen);
