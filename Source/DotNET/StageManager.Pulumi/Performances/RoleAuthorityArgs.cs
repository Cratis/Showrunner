// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// A service AuthProxy asks for the roles of the person who signed in, such as the role authority of the application's Cratis Identity.
/// </summary>
public sealed class RoleAuthorityArgs
{
    /// <summary>
    /// Gets the name of the authority, unique within the proxy.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the address of the authority's role endpoint, such as <c>https://identity.example/.cratis/access/{product}/me</c>.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// Gets whether the authority only contributes roles (<c>BestEffort</c>, the default) or can also deny (<c>Required</c>), or null for the default.
    /// </summary>
    public string? IdentityVerification { get; init; }

    /// <summary>
    /// Gets how long AuthProxy waits for the authority, as a time span such as <c>00:00:05</c>, or null for AuthProxy's default.
    /// </summary>
    public string? Timeout { get; init; }

    /// <summary>
    /// Gets the key AuthProxy signs the call with, which the authority verifies, or null to send it unsigned.
    /// </summary>
    public AuthProxySigningArgs? ForwardedIdentity { get; init; }

    /// <summary>
    /// Builds the spec of the authority.
    /// </summary>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec() =>
        SpecExtensions.NewSpec()
            .Put("name", Name)
            .Put("url", Url)
            .Put("identityVerification", IdentityVerification)
            .Put("timeout", Timeout)
            .PutObject("forwardedIdentity", ForwardedIdentity?.ToSpec() ?? SpecExtensions.NewSpec());
}
