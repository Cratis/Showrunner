// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The port to whatever sets up the product's control room when a person pastes an enrollment bundle: it keeps the control room's code where the
/// operator reads it and declares the control room, so the operator enrolls and opens its tunnel. It needs no network of its own beyond the cluster.
/// </summary>
/// <remarks>
/// Optional. A product that registers none still links its Chronicle from a bundle; the control room part of the bundle is then left alone.
/// </remarks>
public interface IControlRoomRegistration
{
    /// <summary>
    /// Sets up the control room with the code that enrolls it. An implementation never logs or reports the code, and is idempotent: a second call replaces
    /// the first.
    /// </summary>
    /// <param name="enrollmentCode">The code the control room redeems.</param>
    /// <param name="tunnel">The address of the control plane's tunnel, or empty when the code carries it.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task Register(string enrollmentCode, string tunnel, CancellationToken cancellationToken);
}
