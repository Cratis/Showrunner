// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A place in a tenant the product is given when it is deployed, before anybody has decided it through the operator.
/// </summary>
public class InitialAccessSpec
{
    /// <summary>
    /// Gets or sets the tenant.
    /// </summary>
    [Description("The tenant the member is given a place in.")]
    public string Tenant { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identity provider.
    /// </summary>
    [Description("The identity provider the member is known by, for example github.")]
    public string IdentityProvider { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the subject.
    /// </summary>
    [Description("The subject of the member with that identity provider, for example the number GitHub gives the person.")]
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the role.
    /// </summary>
    [Description("The role the member is given.")]
    public string Role { get; set; } = string.Empty;
}
