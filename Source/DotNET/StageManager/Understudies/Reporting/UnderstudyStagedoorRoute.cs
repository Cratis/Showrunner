// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Reports what is about some of the event stores to another environment of Stagedoor, when the Chronicle holds the event stores of more than one product.
/// </summary>
public class UnderstudyStagedoorRoute
{
    /// <summary>
    /// Gets or sets the name of the route, which names the Secret the identity is kept in. Lower-case letters, digits and dashes.
    /// </summary>
    [Description("The name of the route. It names the Secret the route's identity is kept in, so it is lower-case letters, digits and dashes.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the event stores the route reports, and serves downloads of.
    /// </summary>
    [Description("The event stores whose backups are reported through this route, and whose files this route may download. No other route or the default may name them.")]
    public IList<string> EventStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the Secret holding the enrollment code of the route's environment.
    /// </summary>
    [Description("The Secret that holds the enrollment code for the stage-manager role of this route's environment under the key 'code', until it has been redeemed.")]
    public string EnrollmentSecret { get; set; } = string.Empty;
}
