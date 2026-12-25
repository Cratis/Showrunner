// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Findings;

/// <summary>
/// A finding a product raised is gone: the product checked again and the problem was no longer there, whether it went away by itself or because a remedy worked.
/// </summary>
/// <param name="Product">The name of the product.</param>
/// <param name="Key">The key of the finding that ended.</param>
/// <param name="FirstSeen">When the finding that ended was first seen, which tells a recurrence from the same finding.</param>
/// <param name="RecoveredAt">When the product saw that it was gone.</param>
[EventType]
[Public]
[Audience]
public record ProductFindingRecovered(string Product, string Key, DateTimeOffset FirstSeen, DateTimeOffset RecoveredAt);
