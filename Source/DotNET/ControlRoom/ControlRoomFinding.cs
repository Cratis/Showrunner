// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A finding of the environment's watchdog that is still open.
/// </summary>
/// <param name="Key">The stable key of the finding, such as <c>pod:shop/web:CrashLoopBackOff</c>.</param>
/// <param name="Severity">How bad it is: <c>Information</c>, <c>Warning</c> or <c>Critical</c>.</param>
/// <param name="FirstSeen">When it was first seen.</param>
public record ControlRoomFinding(string Key, string Severity, DateTimeOffset FirstSeen);
