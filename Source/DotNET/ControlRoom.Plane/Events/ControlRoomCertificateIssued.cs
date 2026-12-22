// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// A certificate was issued to an environment, at enrollment or when it renewed.
/// </summary>
/// <param name="Serial">The serial number.</param>
/// <param name="NotAfter">When it stops being valid.</param>
[EventType]
public record ControlRoomCertificateIssued(string Serial, DateTimeOffset NotAfter);
