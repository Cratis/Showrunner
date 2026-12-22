// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// The answer to a redemption or a renewal, as the environment reads it.
/// </summary>
/// <param name="Outcome">0 when a certificate was issued, 1 when it was refused, 2 when the request was not valid.</param>
/// <param name="Certificate">The certificate, as base64 DER, or empty.</param>
/// <param name="Authority">The authority certificate, as base64 DER, or empty.</param>
/// <param name="Identity">The identity in the certificate, or empty.</param>
/// <param name="Serial">The serial of the certificate, or empty.</param>
/// <param name="NotAfter">When it expires.</param>
/// <param name="Endpoint">The public endpoint of the control plane, or empty.</param>
public record ControlRoomIssuance(int Outcome, string Certificate, string Authority, string Identity, string Serial, DateTimeOffset NotAfter, string Endpoint)
{
    /// <summary>
    /// Gets an answer that issues nothing.
    /// </summary>
    /// <param name="outcome">1 for refused, 2 for not valid.</param>
    /// <returns>The answer.</returns>
    public static ControlRoomIssuance Refused(int outcome) => new(outcome, string.Empty, string.Empty, string.Empty, string.Empty, default, string.Empty);
}
