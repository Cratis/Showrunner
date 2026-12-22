// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// How the control plane's enrollment authority issues.
/// </summary>
/// <param name="Endpoint">The public address of the control plane's tunnel and enrollment endpoint.</param>
/// <param name="CertificateLifetime">How long a client certificate lives. An environment renews it after half of that.</param>
public record ControlRoomAuthorityOptions(string Endpoint, TimeSpan CertificateLifetime)
{
    /// <summary>
    /// Gets options with a one-day certificate.
    /// </summary>
    /// <param name="endpoint">The public address of the control plane.</param>
    /// <returns>The options.</returns>
    public static ControlRoomAuthorityOptions For(string endpoint) => new(endpoint, TimeSpan.FromDays(1));
}
