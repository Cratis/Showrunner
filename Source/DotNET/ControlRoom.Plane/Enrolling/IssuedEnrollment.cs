// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling;

/// <summary>
/// What a person is shown once when an enrollment is made: the bundle to paste where the environment is connected.
/// </summary>
/// <param name="Bundle">The bundle: the control room code, and the kernel code when one was given, in one string.</param>
/// <param name="ExpiresAt">When the code stops being redeemable.</param>
public record IssuedEnrollment(string Bundle, DateTimeOffset ExpiresAt)
{
    /// <inheritdoc/>
    public override string ToString() => "IssuedEnrollment { Bundle = ***, ExpiresAt = " + ExpiresAt + " }";
}
