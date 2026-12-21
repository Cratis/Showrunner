// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Whether a control room holds a certificate, and why not when it does not.
/// </summary>
/// <param name="Credentials">The credentials, or null.</param>
/// <param name="Reason">A short, machine-readable reason in CamelCase when there are none, or empty.</param>
/// <param name="Message">What to tell a person, never containing a secret.</param>
public record ControlRoomEnrollmentState(ControlRoomCredentials? Credentials, string Reason, string Message)
{
    /// <summary>
    /// Gets a value indicating whether the control room holds a certificate.
    /// </summary>
    public bool Enrolled => Credentials is not null;
}
