// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A service AuthProxy asks for the roles of the person who signed in, such as the role authority of the application's Cratis Identity.
/// AuthProxy unions the roles it is told with the ones the identity provider gave, and forwards them with the rest of the identity.
/// </summary>
public class AuthProxyRoleAuthority
{
    /// <summary>
    /// Gets or sets a name for the authority, unique within the proxy, for logs and telemetry.
    /// </summary>
    [Required]
    [Description("A name for the authority, unique within the proxy, for logs and telemetry.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the authority's role endpoint.
    /// </summary>
    [Required]
    [Description("The address of the role authority endpoint, such as https://identity.example/.cratis/access/<product>/me for Cratis Identity. HTTPS, except for a loopback address. Needs AuthProxy 2.78.0 or later.")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the authority only contributes roles or can also deny.
    /// </summary>
    [Description("BestEffort (default): the authority contributes roles only. Required: a refusal from the authority denies, and an authority that cannot be reached answers 503.")]
    public string? IdentityVerification { get; set; }

    /// <summary>
    /// Gets or sets how long AuthProxy waits for the authority.
    /// </summary>
    [Description("How long AuthProxy waits for the authority, as a time span such as 00:00:05. Omit to keep AuthProxy's default of ten seconds.")]
    public string? Timeout { get; set; }

    /// <summary>
    /// Gets or sets the key AuthProxy signs the call with.
    /// </summary>
    [Description("Signs the call to the authority, which then verifies who asks. Omit to send it unsigned. Never the key of another audience.")]
    public AuthProxySigning? ForwardedIdentity { get; set; }
}
