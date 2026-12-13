// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// The systems that call a product, such as integrations, MCP clients and API callers, as the product reported them for each
/// environment it reports from. It is what an operator picks from to grant an audience to one system, see
/// <see cref="AudienceLevel.NamedSystem"/>.
/// </summary>
/// <remarks>
/// It is built from the facts the product publishes when it knows a system, knows it differently or no longer knows it. Until
/// a product has reported, it has no <see cref="Environments"/> and nothing is claimed about it. A grant to a system the
/// product no longer reports stays in the guest list: listing says who can be picked, it does not decide who holds what.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Environments">The systems of each environment, in the order of the environments' names.</param>
[ReadModel]
public record ProductSystems(Product Product, IEnumerable<EnvironmentSystems> Environments)
{
    /// <summary>
    /// Observes the systems that call a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/>.</param>
    /// <returns>An observable of the systems the product reported; it holds one item once the product has reported.</returns>
    [Authorize(Policy = GuestListAuthoring.Policy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductSystems>> ForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductSystems>(systems => systems.Product == product);

    /// <summary>
    /// Takes a system the product knows.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductSystems Reduce(SystemDeclared @event, ProductSystems? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, systems => Put(systems, new(@event.ClientId, @event.Kind, @event.Name)));

    /// <summary>
    /// Takes a system the product knows as another kind or by another name.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductSystems Reduce(SystemChanged @event, ProductSystems? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, systems => Put(systems, new(@event.ClientId, @event.Kind, @event.Name)));

    /// <summary>
    /// Takes a system the product no longer knows.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductSystems Reduce(SystemNoLongerDeclared @event, ProductSystems? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, systems => systems.Where(system => system.ClientId != @event.ClientId));

    static IEnumerable<SystemDeclaration> Put(IEnumerable<SystemDeclaration> systems, SystemDeclaration system) =>
        systems.Where(existing => existing.ClientId != system.ClientId).Append(system);

    static class Reducing
    {
        public static ProductSystems Change(ProductSystems? current, EventContext context, EnvironmentName environment, Func<IEnumerable<SystemDeclaration>, IEnumerable<SystemDeclaration>> change)
        {
            var state = current ?? new(new Product(context.EventSourceId.Value), []);
            var before = state.Environments.FirstOrDefault(declared => declared.Environment == environment)?.Systems ?? [];
            var after = new EnvironmentSystems(environment, context.Occurred, [.. change(before).OrderBy(system => system.ClientId.Value, StringComparer.Ordinal)]);
            return state with
            {
                Environments = [.. state.Environments.Where(declared => declared.Environment != environment).Append(after).OrderBy(declared => declared.Environment.Value, StringComparer.Ordinal)]
            };
        }
    }
}
