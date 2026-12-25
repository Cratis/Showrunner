// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane;

/// <summary>
/// Configures the control plane.
/// </summary>
public class ControlRoomPlaneOptions
{
    /// <summary>
    /// Gets or sets the public HTTPS address environments reach the control plane at, for example <c>https://tunnel.example.com</c>. It is in every
    /// enrollment code, and the tunnel's server certificate is issued for its host.
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how long an enrollment code can be redeemed. One day by default.
    /// </summary>
    public TimeSpan EnrollmentLifetime { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets or sets how long an environment's certificate lives before it renews it. One day by default.
    /// </summary>
    public TimeSpan CertificateLifetime { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets or sets how long the authority is valid after it is created. Ten years by default.
    /// </summary>
    public TimeSpan AuthorityLifetime { get; set; } = TimeSpan.FromDays(3650);

    /// <summary>
    /// Gets or sets how long the tunnel's server certificate lives. It is issued again when less than thirty days are left of it. A year by default.
    /// </summary>
    public TimeSpan ServerCertificateLifetime { get; set; } = TimeSpan.FromDays(365);

    /// <summary>
    /// Gets or sets the name the authority's custody is kept under: the Secret name in Kubernetes, or the folder name for the file store.
    /// <c>control-room-authority</c> by default.
    /// </summary>
    public string AuthorityName { get; set; } = "control-room-authority";

    /// <summary>
    /// Gets or sets the folder the file key store keeps the authority in. When set, the file store is used instead of a Kubernetes Secret.
    /// </summary>
    public string? AuthorityDirectory { get; set; }

    /// <summary>
    /// Gets or sets the Kubernetes namespace the authority's Secret lives in. The namespace of the pod when empty.
    /// </summary>
    public string AuthorityNamespace { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the port the tunnel listens on, which <c>ListenControlRoomTunnel</c> sets. When it is set, the tunnel and the enrollment routes
    /// are answered on that port only, and nothing else of the application is answered there. Zero means the host draws that line itself.
    /// </summary>
    public int ListenerPort { get; set; }
}
