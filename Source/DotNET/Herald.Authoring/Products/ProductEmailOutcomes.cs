// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What became of the emails of a product that came from, or concern, the operator, as the operator's screen shows it.
/// </summary>
/// <remarks>
/// An email ends in one outcome: a later report of the same email replaces the earlier one, so an email that failed and was
/// then sent reads as sent. The outcomes hold no recipient and no value.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Outcomes">The outcomes, oldest first.</param>
[ReadModel]
public record ProductEmailOutcomes(Product Product, IEnumerable<EmailOutcome> Outcomes)
{
    /// <summary>
    /// Observes what became of a product's emails.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>The outcomes, again every time one is reported.</returns>
    [Authorize(Policy = HeraldAuthoring.ReadPolicy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductEmailOutcomes>> OutcomesForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductEmailOutcomes>(outcomes => outcomes.Product == product);

    /// <summary>
    /// Records what became of an email.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailOutcomes Reduce(ProductReportedEmailOutcome @event, ProductEmailOutcomes? current, EventContext context)
    {
        var state = current ?? new(new Product(context.EventSourceId.Value), []);
        var outcome = new EmailOutcome(@event.EmailId, @event.Outcome, @event.Kind, @event.Language, @event.Attempts, @event.Reason, @event.RequestId, context.Occurred);
        return state with { Outcomes = [.. state.Outcomes.Where(held => held.EmailId != @event.EmailId), outcome] };
    }
}
