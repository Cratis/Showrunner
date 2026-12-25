// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Represents how an operator application may drive Herald. Everything here is optional: a host that sets none of it
/// behaves exactly as it does without an operator, from files and configuration alone.
/// </summary>
/// <remarks>
/// SMTP settings and credentials are not part of this and are never carried by an event: they stay in
/// <see cref="HeraldOptions.Smtp"/> and the application's secrets.
/// </remarks>
public class HeraldOperatorOptions
{
    /// <summary>
    /// The prefix of the event source an email requested by an operator is recorded under, followed by the request id.
    /// </summary>
    public const string RequestAboutPrefix = "operator-request-";

    /// <summary>
    /// Gets or sets the id of the product, which every event between the product and its operator is appended under.
    /// Required when an operator is connected.
    /// </summary>
    public string Product { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience the product reports to: what it declares and publishes is addressed to it. Without it the
    /// product publishes nothing to an operator, because every contract event requires an audience.
    /// </summary>
    public string? OperatorAudience { get; set; }

    /// <summary>
    /// Gets or sets the audience the product reads from the operator's outbox. Defaults to <see cref="Product"/>.
    /// </summary>
    public string? ProductAudience { get; set; }

    /// <summary>
    /// Gets or sets the event stores of the operators whose outbox the product subscribes to.
    /// </summary>
    public IList<EventStoreName> OperatorStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the environment the product runs in. The latest declaration of this environment counts, and an event
    /// for another environment is ignored. Defaults to <c>production</c>.
    /// </summary>
    public string Environment { get; set; } = "production";

    /// <summary>
    /// Gets or sets the email kinds an operator may ask the product to send. A request for another kind is refused.
    /// </summary>
    public IList<string> RequestableKinds { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the outcome of every email is published to the operator, and not only of the
    /// emails that came from, or concern, the operator. Defaults to <see langword="false" />: a product's own mail stays private.
    /// </summary>
    public bool PublishAllOutcomes { get; set; }

    /// <summary>
    /// Gets a value indicating whether the product reports to an operator.
    /// </summary>
    public bool Reports => !string.IsNullOrWhiteSpace(OperatorAudience) && !string.IsNullOrWhiteSpace(Product);

    /// <summary>
    /// Gets a value indicating whether the product listens to an operator.
    /// </summary>
    public bool Listens => OperatorStores.Count > 0 && !string.IsNullOrWhiteSpace(Product);

    /// <summary>
    /// Gets the audience the product reads from the operator's outbox.
    /// </summary>
    public string ReadAudience => string.IsNullOrWhiteSpace(ProductAudience) ? Product : ProductAudience;
}
