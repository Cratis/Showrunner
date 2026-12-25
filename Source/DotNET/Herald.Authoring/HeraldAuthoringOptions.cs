// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Authoring;

/// <summary>
/// Represents the settings of Herald's authoring side, which the host binds from its configuration.
/// </summary>
public class HeraldAuthoringOptions
{
    /// <summary>
    /// Gets or sets the event stores of the products that report to this operator. The operator subscribes to the outbox of
    /// each, to learn what the product declared, what it refused and what became of the emails.
    /// </summary>
    public IList<EventStoreName> ProductStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the audience the products address what they report to: the same name the products have as their
    /// <c>OperatorAudience</c>. Required when <see cref="ProductStores"/> is not empty, because every contract event is
    /// addressed and an unfiltered subscription would receive what is meant for others.
    /// </summary>
    public string? Audience { get; set; }

    /// <summary>
    /// Gets or sets the event store namespace the operator keeps its decisions in. Defaults to <c>Default</c>.
    /// </summary>
    public EventStoreNamespaceName Namespace { get; set; } = EventStoreNamespaceName.Default;

    /// <summary>
    /// Gets or sets how often the background work checks that the operator is connected to its products. Defaults to a minute.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromMinutes(1);
}
