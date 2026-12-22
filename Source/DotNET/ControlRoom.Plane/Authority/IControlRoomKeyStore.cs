// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// Keeps the certificate authority, with its private key, so that every process and every restart of the control plane answers with the same one.
/// </summary>
public interface IControlRoomKeyStore
{
    /// <summary>
    /// Loads the authority.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the call.</param>
    /// <returns>The certificate with its private key, or <see langword="null"/> when none was kept yet.</returns>
    Task<ControlRoomKeys?> Load(CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the authority, only when none is kept yet.
    /// </summary>
    /// <param name="keys">The authority to keep.</param>
    /// <param name="cancellationToken">A token to cancel the call.</param>
    /// <returns><see langword="true"/> when this call kept it, <see langword="false"/> when another process was first.</returns>
    Task<bool> TryCreate(ControlRoomKeys keys, CancellationToken cancellationToken);
}
