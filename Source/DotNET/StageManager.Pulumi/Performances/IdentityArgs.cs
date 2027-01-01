// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// The access control service of an application: exactly one per-application Cratis Identity. Declaring it turns it on; leave
/// <see cref="PerformanceArgs.Identity"/> out and none runs.
/// </summary>
/// <remarks>
/// It needs <see cref="PerformanceArgs.AuthProxy"/> and an event store of the application. The operator generates the key AuthProxy signs its
/// calls with and the certificate the service answers with, makes it AuthProxy's role authority, and gives it the application's Ante lobby
/// when <see cref="PerformanceArgs.Onboarding"/> is declared.
/// </remarks>
public sealed class IdentityArgs
{
    /// <summary>
    /// Gets the id of the product, a Guid, as its operator knows it.
    /// </summary>
    public required string Product { get; init; }

    /// <summary>
    /// Gets the per-application Cratis Identity image, or null for the operator's default.
    /// </summary>
    public string? Image { get; init; }

    /// <summary>
    /// Gets the stores whose outbox publishes the operator's decisions. Empty for the operator's default, Direct.
    /// </summary>
    public IList<string> OperatorStores { get; init; } = [];

    /// <summary>
    /// Gets the environment whose declaration of roles counts, or null for Production.
    /// </summary>
    public string? DeclarationEnvironment { get; init; }

    /// <summary>
    /// Gets the tenant of the organization that owns the solution, or null when there is none.
    /// </summary>
    public string? OwnerTenant { get; init; }

    /// <summary>
    /// Gets the subjects who may operate from the service's own shell. Empty means nobody.
    /// </summary>
    public IList<string> Operators { get; init; } = [];

    /// <summary>
    /// Gets the places in tenants the product is given when it is deployed, such as its first administrators. Empty for none.
    /// </summary>
    public IList<InitialAccessArgs> InitialAccess { get; init; } = [];

    /// <summary>
    /// Gets the event store the service keeps its own work in, or null for the operator's default.
    /// </summary>
    public string? EventStore { get; init; }

    /// <summary>
    /// Gets the resources of the container, or null for none.
    /// </summary>
    public ApplicationResourcesArgs? Resources { get; init; }

    /// <summary>
    /// Translates the arguments to the <c>identity</c> block of the spec.
    /// </summary>
    /// <returns>The block.</returns>
    internal Dictionary<string, object> ToSpec()
    {
        var spec = SpecExtensions.NewSpec()
            .Put("enabled", true)
            .Put("product", Product)
            .Put("image", Image)
            .PutList("operatorStores", OperatorStores)
            .Put("declarationEnvironment", DeclarationEnvironment)
            .Put("ownerTenant", OwnerTenant)
            .PutList("operators", Operators)
            .PutList("initialAccess", InitialAccess.Select(access => access.ToSpec()))
            .Put("eventStore", EventStore);
        return Resources is null ? spec : spec.PutObject("resources", Resources.ToSpec());
    }
}
