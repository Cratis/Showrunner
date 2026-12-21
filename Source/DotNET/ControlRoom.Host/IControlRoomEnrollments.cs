// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// What the control plane keeps about the enrollments of its environments. A code is single use and expires, and what is kept about it is never the
/// secret itself.
/// </summary>
public interface IControlRoomEnrollments
{
    /// <summary>
    /// Spends an enrollment code, once. The secret is checked against what was kept, the code must not have expired, been revoked or been spent,
    /// and two redemptions racing for it must not both win.
    /// </summary>
    /// <param name="enrollmentId">The id of the enrollment.</param>
    /// <param name="secret">The secret in the code.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The identity the certificate is issued for, as a URI, or null when the code cannot be spent.</returns>
    Task<string?> Claim(string enrollmentId, string secret, CancellationToken cancellationToken);

    /// <summary>
    /// Records that a certificate was issued, before it is handed out.
    /// </summary>
    /// <param name="identity">The identity in the certificate.</param>
    /// <param name="serial">The serial of the certificate.</param>
    /// <param name="notAfter">When it expires.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task Issued(string identity, string serial, DateTimeOffset notAfter, CancellationToken cancellationToken);
}
