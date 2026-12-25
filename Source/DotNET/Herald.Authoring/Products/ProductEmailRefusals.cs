// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What a product refused of what the operator sent, as the operator's screen shows it: the request, what it concerned and why.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Refusals">The refusals, oldest first.</param>
[ReadModel]
public record ProductEmailRefusals(Product Product, IEnumerable<EmailRefusal> Refusals)
{
    /// <summary>
    /// Observes what a product refused.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>What the product refused, again every time it refuses something.</returns>
    [Authorize(Policy = HeraldAuthoring.ReadPolicy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductEmailRefusals>> RefusalsForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductEmailRefusals>(refusals => refusals.Product == product);

    /// <summary>
    /// Adds a refusal.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailRefusals Reduce(ProductRefusedEmailDecision @event, ProductEmailRefusals? current, EventContext context)
    {
        var state = current ?? new(new Product(context.EventSourceId.Value), []);
        return state with { Refusals = [.. state.Refusals, new EmailRefusal(@event.RequestId, @event.Subject, @event.Kind, @event.Reason, context.Occurred)] };
    }
}
