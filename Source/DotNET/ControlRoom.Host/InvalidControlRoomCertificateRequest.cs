// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Thrown when a certificate request cannot be issued from.
/// </summary>
/// <param name="reason">Why, in words that are safe to log.</param>
public class InvalidControlRoomCertificateRequest(string reason) : Exception($"The certificate request is not valid: {reason}.");
