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
    [Description("The address of the control plane to connect out to. Optional: the enrollment code carries the address of the authority that issued it, and that is used when this is empty.")]
    public string Endpoint { get; set; } = string.Empty;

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
    [Description("The operations the control plane may ask this environment to run without a grant, and the capabilities they became: status, restart-deployment and so on. Empty allows none. Prefer capabilities, which this stays working beside.")]
    public IList<string> AllowedOperations { get; set; } = [];

    /// <summary>
    /// Gets or sets what may be granted, to whom and for how long.
    /// </summary>
    [Description("What may be granted on this environment, per capability or family of capabilities: to which holders, for how long and whether a second person must approve. A capability no rule names is not offered. Operations in allowedOperations are offered as the capabilities they became.")]
    public IList<ControlRoomCapabilityRule> Capabilities { get; set; } = [];

    /// <summary>
    /// Gets or sets the most grants that may be active at once.
    /// </summary>
    [Description("The most grants that may be active at once. Zero is no ceiling.")]
    public int MaximumActiveGrants { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether agent sessions may be given grants at all.
    /// </summary>
    [Description("Whether an agent may act under a grant here. Set it to false to turn agent sessions off for this environment.")]
    public bool AgentSessions { get; set; } = true;

    /// <summary>
    /// Gets or sets the namespaces the control plane may read and act in.
    /// </summary>
    [Description("The namespaces the control plane may report on and restart deployments in. Empty means only the namespace of this resource.")]
    public IList<string> Namespaces { get; set; } = [];
}
