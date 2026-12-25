// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What a product declared about the email it sends, as the operator's screen shows it: the kinds, their languages and
/// values, the look and the sender name, per environment.
/// </summary>
/// <remarks>
/// It is a self-reducing read model over the stream of the product. The latest declaration of an environment counts, as it does
/// in the product. It holds no recipient, no value of an email and no credential, because the declaration holds none.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Environments">What it declared, by environment.</param>
[ReadModel]
public record ProductEmailKinds(Product Product, IEnumerable<EnvironmentEmailKinds> Environments)
{
    /// <summary>
    /// Observes what a product declared.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>What the product declared, again every time it declares.</returns>
    [Authorize(Policy = HeraldAuthoring.ReadPolicy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductEmailKinds>> KindsForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductEmailKinds>(kinds => kinds.Product == product);

    /// <summary>
    /// Finds what a product declared for an environment.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The declaration, or <see langword="null"/> when the product declared none for it.</returns>
    public EnvironmentEmailKinds? Of(string environment) => Environments.FirstOrDefault(declared => declared.Environment == environment);

    /// <summary>
    /// Takes the declaration of an environment in place of the one before it.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailKinds Reduce(ProductDeclaredEmailKinds @event, ProductEmailKinds? current, EventContext context)
    {
        var state = current ?? new(new Product(context.EventSourceId.Value), []);
        var declared = new EnvironmentEmailKinds(@event.Environment, @event.Kinds, @event.BrandColor, @event.Footer, @event.SenderName);
        return state with { Environments = [.. state.Environments.Where(held => held.Environment != @event.Environment), declared] };
    }
}
