// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// The parts of a product an operator can suspend, as the product reported them for each environment: every module,
/// feature, slice, command, query and screen, so the operator picks the part to suspend from the list.
/// </summary>
/// <remarks>
/// It is a self-reducing read model over the stream of the product, built from the facts the product publishes when a part
/// is declared or no longer declared. A part the product no longer has leaves the list. Until a product reports, it holds
/// nothing about it.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Environments">The parts of each environment, in the order of the environments' names.</param>
[ReadModel]
public record ProductParts(Product Product, IEnumerable<EnvironmentParts> Environments)
{
    const string Module = "Module";
    const string Feature = "Feature";
    const string Slice = "Slice";
    const string Command = "Command";
    const string Query = "Query";
    const string Screen = "Screen";

    /// <summary>
    /// Observes the parts of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>The parts of the product, again every time it reports.</returns>
    [Authorize(Policy = GuestListAuthoring.Policy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductParts>> ForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductParts>(parts => parts.Product == product);

    /// <summary>
    /// Takes a module the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(ModuleDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Module, @event.Path, @event.Name));

    /// <summary>
    /// Takes a module the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(ModuleNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Module, @event.Path);

    /// <summary>
    /// Takes a feature the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(FeatureDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Feature, @event.Path, @event.Name));

    /// <summary>
    /// Takes a feature the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(FeatureNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Feature, @event.Path);

    /// <summary>
    /// Takes a slice the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(SliceDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Slice, @event.Path, @event.Name));

    /// <summary>
    /// Takes a slice the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(SliceNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Slice, @event.Path);

    /// <summary>
    /// Takes a command the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(CommandDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Command, @event.Path, @event.Name));

    /// <summary>
    /// Takes a command the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(CommandNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Command, @event.Path);

    /// <summary>
    /// Takes a query the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(QueryDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Query, @event.Path, @event.Name));

    /// <summary>
    /// Takes a query the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(QueryNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Query, @event.Path);

    /// <summary>
    /// Takes a screen the product has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(ScreenDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Declare(current, context, @event.Environment, new(Screen, @event.Path, @event.Name));

    /// <summary>
    /// Takes a screen the product no longer has.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductParts Reduce(ScreenNoLongerDeclared @event, ProductParts? current, EventContext context) =>
        Reducing.Remove(current, context, @event.Environment, Screen, @event.Path);

    static class Reducing
    {
        public static ProductParts Declare(ProductParts? current, EventContext context, EnvironmentName environment, PartDeclaration part) =>
            Change(current, context, environment, parts => parts.Where(existing => existing.Path != part.Path).Append(part));

        public static ProductParts Remove(ProductParts? current, EventContext context, EnvironmentName environment, string kind, PartPath path) =>
            Change(current, context, environment, parts => parts.Where(existing => existing.Path != path || existing.Kind != kind));

        static ProductParts Change(ProductParts? current, EventContext context, EnvironmentName environment, Func<IEnumerable<PartDeclaration>, IEnumerable<PartDeclaration>> change)
        {
            var state = current ?? new(new Product(context.EventSourceId.Value), []);
            var before = state.Environments.FirstOrDefault(declared => declared.Environment == environment)?.Parts ?? [];
            var after = new EnvironmentParts(environment, context.Occurred, [.. change(before).OrderBy(part => part.Path.Value, StringComparer.Ordinal)]);
            return state with
            {
                Environments = [.. state.Environments.Where(declared => declared.Environment != environment).Append(after).OrderBy(declared => declared.Environment.Value, StringComparer.Ordinal)]
            };
        }
    }
}
