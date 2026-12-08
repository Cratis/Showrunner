// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Reports to Cratis Direct through Stagedoor: the Understudy enrolls once with a code, then sends what happened to its backups, and the files Direct asks for, over
/// HTTPS requests it signs with an identity of its own. Direct is never the one to connect in.
/// </summary>
public class UnderstudyStagedoor
{
    /// <summary>
    /// Gets or sets the address of Stagedoor.
    /// </summary>
    [Description("The HTTPS address of Stagedoor, such as https://direct.cratis.io. It must be the host the enrollment code names.")]
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret holding the enrollment code.
    /// </summary>
    [Description("The Secret that holds the enrollment code for the stage-manager role under the key 'code', until it has been redeemed. Once enrolled, the identity is kept in a Secret the operator makes, and this one can be removed.")]
    public string EnrollmentSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the routes for a Chronicle that holds the event stores of more than one product.
    /// </summary>
    [Description("Routes for a Chronicle that holds the event stores of more than one product, each enrolled as its own environment: what is about the event stores of a route is reported through that route, and only that route may download their files. What is about no event store, and every other event store, goes through the Secret above.")]
    public IList<UnderstudyStagedoorRoute> Routes { get; set; } = [];

    /// <summary>
    /// Finds the route that owns an event store.
    /// </summary>
    /// <param name="eventStore">The event store, or empty for what is about none.</param>
    /// <returns>The route, or null when the default environment owns it.</returns>
    public UnderstudyStagedoorRoute? RouteFor(string? eventStore) =>
        string.IsNullOrEmpty(eventStore) || eventStore == "_" ? null : Routes.FirstOrDefault(route => route.EventStores.Contains(eventStore, StringComparer.Ordinal));

    /// <summary>
    /// Gets whether a route (or the default, when null) owns the backups of an event store.
    /// </summary>
    /// <param name="route">The route, or null for the default.</param>
    /// <param name="eventStore">The event store the backup is of.</param>
    /// <returns>True when it is that route's to serve.</returns>
    public bool Owns(UnderstudyStagedoorRoute? route, string? eventStore) => RouteFor(eventStore) == route;
}
