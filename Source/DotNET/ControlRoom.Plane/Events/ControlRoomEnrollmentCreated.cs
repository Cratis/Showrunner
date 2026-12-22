// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// An enrollment code was made for an environment. Only a hash of its secret is kept.
/// </summary>
/// <param name="EnrollmentId">The enrollment, which names the environment.</param>
/// <param name="Label">What the person who made it called the environment.</param>
/// <param name="SecretHash">The hash of the secret in the code.</param>
/// <param name="ExpiresAt">When the code stops being redeemable.</param>
[EventType]
public record ControlRoomEnrollmentCreated(string EnrollmentId, string Label, string SecretHash, DateTimeOffset ExpiresAt);
