// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The desired state of a control room: the outbound connection of this environment to its control plane.
/// </summary>
public class ControlRoomSpec
{
    /// <summary>
    /// Gets or sets the address of the control plane's tunnel, which the operator connects out to. Nothing is ever opened in this environment.
    /// </summary>
    [Required]
    [Description("The address of the control plane to connect out to.")]
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SHA-256 of the certificate the control plane's tunnel presents.
    /// </summary>
    [Required]
    [Description("The SHA-256, as hex, of the certificate the control plane's tunnel presents. The operator connects to no other certificate, whatever authority signed it.")]
    public string TunnelPin { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret the operator keeps its certificate, key and authority in.
    /// </summary>
    [Description("The name of the Secret holding the client certificate. The operator writes it when the enrollment is redeemed and renews it before it expires. Defaults to the name of the resource followed by -tunnel.")]
    public string CertificateSecretName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret that holds the enrollment code under the key <c>code</c>.
    /// </summary>
    [Description("The name of the Secret holding the one-time enrollment code under the key 'code'. The operator redeems it once and then removes the code from the Secret.")]
    public string EnrollmentSecretName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the operations the control plane may run in this environment.
    /// </summary>
    [Description("The operations the control plane may ask this environment to run: status and restart-deployment. Empty allows none, so the control room is closed until it is set.")]
    public IList<string> AllowedOperations { get; set; } = [];

    /// <summary>
    /// Gets or sets the namespaces the control plane may read and act in.
    /// </summary>
    [Description("The namespaces the control plane may report on and restart deployments in. Empty means only the namespace of this resource.")]
    public IList<string> Namespaces { get; set; } = [];
}
