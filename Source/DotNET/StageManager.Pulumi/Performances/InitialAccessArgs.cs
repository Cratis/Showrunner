// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// A place in a tenant the product is given when it is deployed, such as its first administrator.
/// </summary>
public sealed class InitialAccessArgs
{
    /// <summary>
    /// Gets the tenant the member is given a place in.
    /// </summary>
    public required string Tenant { get; init; }

    /// <summary>
    /// Gets the identity provider the member is known by, for example github.
    /// </summary>
    public required string IdentityProvider { get; init; }

    /// <summary>
    /// Gets the subject of the member with that identity provider.
    /// </summary>
    public required string Subject { get; init; }

    /// <summary>
    /// Gets the role the member is given.
    /// </summary>
    public required string Role { get; init; }

    /// <summary>
    /// Translates the arguments to an entry of the <c>initialAccess</c> list of the spec.
    /// </summary>
    /// <returns>The entry.</returns>
    internal Dictionary<string, object> ToSpec() => SpecExtensions.NewSpec()
        .Put("tenant", Tenant)
        .Put("identityProvider", IdentityProvider)
        .Put("subject", Subject)
        .Put("role", Role);
}
