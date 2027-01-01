// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The access control service of an application: exactly one per-application Cratis Identity per <see cref="Performance"/>.
/// </summary>
/// <remarks>
/// Turning it on is all it takes: the operator runs the image, generates the key AuthProxy signs its calls with and the certificate
/// the service answers with, makes it AuthProxy's role authority, and, when the application has onboarding, gives it the Ante lobby.
/// </remarks>
public class IdentitySpec
{
    /// <summary>
    /// The image when none is named.
    /// </summary>
    public const string DefaultImage = "cratis/identity:2.6.1";

    /// <summary>
    /// Gets or sets whether the application runs its own Cratis Identity.
    /// </summary>
    [Description("Whether the application runs its own Cratis Identity: access control for its product, answering AuthProxy for the roles of the person who signed in and receiving what the product's operator decides. Needs authProxy.enabled, application.eventStores and product.")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the per-application Cratis Identity image.
    /// </summary>
    [Description("The per-application Cratis Identity image.")]
    public string Image { get; set; } = DefaultImage;

    /// <summary>
    /// Gets or sets the id of the product, as its operator knows it.
    /// </summary>
    [Description("The id of the product, a Guid, as its operator knows it, such as the product's id in Cratis Direct. Decisions addressed to another product are skipped.")]
    public string Product { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the stores whose outbox publishes the operator's decisions. Omit for Direct.
    /// </summary>
    [Description("The stores whose outbox publishes the operator's decisions for the product. Omit for Direct.")]
    public IList<string> OperatorStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the environment whose declaration of roles counts. Omit for Production.
    /// </summary>
    [Description("The environment whose declaration of roles counts. Omit for Production.")]
    public string? DeclarationEnvironment { get; set; }

    /// <summary>
    /// Gets or sets the tenant of the organization that owns the solution.
    /// </summary>
    [Description("The tenant of the organization that owns the solution, whose system owner roles go with its people into every tenant. Omit when there is none.")]
    public string? OwnerTenant { get; set; }

    /// <summary>
    /// Gets or sets the subjects who may operate from the service's own shell.
    /// </summary>
    [Description("The subjects who may operate from the service's own shell. Empty means nobody: the product's operator decides.")]
    public IList<string> Operators { get; set; } = [];

    /// <summary>
    /// Gets or sets the places in tenants the product is given when it is deployed.
    /// </summary>
    [Description("The places in tenants the product is given when it is deployed, such as its first administrators. Identity records each once as if the operator had decided it, so the application has no code of its own that deals with access.")]
    public IList<InitialAccessSpec> InitialAccess { get; set; } = [];

    /// <summary>
    /// Gets or sets the event store the service keeps its own work in. Omit for <c>identity-&lt;name&gt;</c>.
    /// </summary>
    [Description("The event store the service keeps its own work in. Defaults to identity-NAME, so two Performances on one Production never share a store.")]
    public string? EventStore { get; set; }

    /// <summary>
    /// Gets or sets the resources of the container. Omit for none.
    /// </summary>
    [Description("The resource requests and limits of the container. Omit for none.")]
    public ResourcesSpec? Resources { get; set; }
}
