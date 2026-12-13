// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// What a product declares about its availability in each environment it reports from, and how that changed over time. It is
/// the operator's answer to "what can be granted, and since when".
/// </summary>
/// <remarks>
/// It is built from the facts the product publishes, one per change: an audience, a block, a gate, a context value, a persona
/// or a rehearsal declared, changed or no longer declared, and whether every declared audience is granted. The operator's
/// host subscribes to the product's published events and appends them to the event log it reads this from: the product never
/// has to be asked. Until a product has reported, it has no <see cref="Environments"/>, and nothing is claimed about it.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Environments">What each environment declares, in the order of the environments' names.</param>
/// <param name="Changes">What each fact changed, oldest first.</param>
[ReadModel]
public record ProductAvailability(Product Product, IEnumerable<EnvironmentAvailability> Environments, IEnumerable<ProductAvailabilityChange> Changes)
{
    /// <summary>
    /// Observes what a product declares.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/>.</param>
    /// <returns>An observable of what the product declares; it holds one item once the product has reported.</returns>
    [Authorize(Policy = GuestListAuthoring.Policy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductAvailability>> ForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductAvailability>(availability => availability.Product == product);

    /// <summary>
    /// Gets the audiences the product declares in an environment.
    /// </summary>
    /// <param name="primary">The environment that counts when the product reports from more than one.</param>
    /// <returns>The audiences, or <see langword="null"/> when the product has not reported from that environment.</returns>
    /// <remarks>
    /// A product that does not name its environment, and reports from no other, is taken as the primary one.
    /// </remarks>
    public IEnumerable<AudienceName>? DeclaredAudiences(EnvironmentName primary)
    {
        var environments = Environments.ToArray();
        var declaration = environments.FirstOrDefault(environment => environment.Environment == primary)
            ?? (environments.Length == 1 && environments[0].Environment == EnvironmentName.NotSet ? environments[0] : null);
        return declaration?.Audiences.Select(audience => audience.Name).ToArray();
    }

    /// <summary>
    /// Takes that an environment grants every declared audience to everyone.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(EveryDeclaredAudienceGranted @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { EveryDeclaredAudienceGranted = true });

    /// <summary>
    /// Takes that an environment no longer grants every declared audience to everyone.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(EveryDeclaredAudienceNoLongerGranted @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { EveryDeclaredAudienceGranted = false });

    /// <summary>
    /// Takes an audience the model declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AudienceDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Audiences = Put(environment.Audiences, new(@event.Name, @event.Description, @event.Source), AudienceKey) }, added: new(DeclaredItemKind.Audience, @event.Name.Value));

    /// <summary>
    /// Takes an audience the model says something else about.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AudienceChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Audiences = Put(environment.Audiences, new(@event.Name, @event.Description, @event.Source), AudienceKey) }, changed: new(DeclaredItemKind.Audience, @event.Name.Value));

    /// <summary>
    /// Takes an audience the model no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AudienceNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Audiences = Without(environment.Audiences, @event.Name.Value, AudienceKey) }, removed: new(DeclaredItemKind.Audience, @event.Name.Value));

    /// <summary>
    /// Takes an availability block the model declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AvailabilityBlockDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Availabilities = Put(environment.Availabilities, new(@event.Name, @event.Description, @event.Source, @event.Alternatives), BlockKey) }, added: new(DeclaredItemKind.Availability, @event.Name));

    /// <summary>
    /// Takes an availability block the model says something else about.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AvailabilityBlockChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Availabilities = Put(environment.Availabilities, new(@event.Name, @event.Description, @event.Source, @event.Alternatives), BlockKey) }, changed: new(DeclaredItemKind.Availability, @event.Name));

    /// <summary>
    /// Takes an availability block the model no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(AvailabilityBlockNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Availabilities = Without(environment.Availabilities, @event.Name, BlockKey) }, removed: new(DeclaredItemKind.Availability, @event.Name));

    /// <summary>
    /// Takes a gate the model declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(GateDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Gates = Put(environment.Gates, new(@event.Target, @event.Alternatives), GateKey) }, added: new(DeclaredItemKind.Gate, @event.Target));

    /// <summary>
    /// Takes a gate the model opens in other ways.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(GateChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Gates = Put(environment.Gates, new(@event.Target, @event.Alternatives), GateKey) }, changed: new(DeclaredItemKind.Gate, @event.Target));

    /// <summary>
    /// Takes a gate the model no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(GateNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Gates = Without(environment.Gates, @event.Target, GateKey) }, removed: new(DeclaredItemKind.Gate, @event.Target));

    /// <summary>
    /// Takes a context value the model provides.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(ContextValueDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { ContextValues = Put(environment.ContextValues, new(@event.Name, @event.Type, @event.Origin, @event.Scope, @event.Required), ValueKey) }, added: new(DeclaredItemKind.ContextValue, @event.Name));

    /// <summary>
    /// Takes a context value the model says something else about.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(ContextValueChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { ContextValues = Put(environment.ContextValues, new(@event.Name, @event.Type, @event.Origin, @event.Scope, @event.Required), ValueKey) }, changed: new(DeclaredItemKind.ContextValue, @event.Name));

    /// <summary>
    /// Takes a context value the model no longer provides.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(ContextValueNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { ContextValues = Without(environment.ContextValues, KeyOf(@event.Scope, @event.Name), ValueKey) }, removed: new(DeclaredItemKind.ContextValue, @event.Name));

    /// <summary>
    /// Takes a persona the model declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(PersonaDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Personas = Put(environment.Personas, new(@event.Name, @event.Audiences), PersonaKey) }, added: new(DeclaredItemKind.Persona, @event.Name));

    /// <summary>
    /// Takes a persona the model gives other audiences.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(PersonaChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Personas = Put(environment.Personas, new(@event.Name, @event.Audiences), PersonaKey) }, changed: new(DeclaredItemKind.Persona, @event.Name));

    /// <summary>
    /// Takes a persona the model no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(PersonaNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Personas = Without(environment.Personas, @event.Name, PersonaKey) }, removed: new(DeclaredItemKind.Persona, @event.Name));

    /// <summary>
    /// Takes a rehearsal the application declares, with its preset and who it is there for.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(RehearsalDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(
            current,
            context,
            @event.Environment,
            environment => environment with
            {
                Rehearsals = Put(environment.Rehearsals, new(@event.Name, @event.Description, @event.Grants, @event.Suspends), RehearsalKey),
                RehearsalAccess = Access(environment.RehearsalAccess, @event.Name, @event.Availability, @event.OverridesAvailability)
            },
            added: new(DeclaredItemKind.Rehearsal, @event.Name.Value));

    /// <summary>
    /// Takes a rehearsal whose preset or description changed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(RehearsalPresetChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Rehearsals = Put(environment.Rehearsals, new(@event.Name, @event.Description, @event.Grants, @event.Suspends), RehearsalKey) }, changed: new(DeclaredItemKind.Rehearsal, @event.Name.Value));

    /// <summary>
    /// Takes a rehearsal that is there for someone else.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(RehearsalAccessChanged @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { RehearsalAccess = Access(environment.RehearsalAccess, @event.Name, @event.Availability, @event.OverridesAvailability) }, changed: new(DeclaredItemKind.Rehearsal, @event.Name.Value));

    /// <summary>
    /// Takes a rehearsal the application no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAvailability Reduce(RehearsalNoLongerDeclared @event, ProductAvailability? current, EventContext context) =>
        Reducing.Change(
            current,
            context,
            @event.Environment,
            environment => environment with
            {
                Rehearsals = Without(environment.Rehearsals, @event.Name.Key, RehearsalKey),
                RehearsalAccess = Access(environment.RehearsalAccess, @event.Name, [], [])
            },
            removed: new(DeclaredItemKind.Rehearsal, @event.Name.Value));

    static IEnumerable<RehearsalAccessDeclaration> Access(IEnumerable<RehearsalAccessDeclaration> access, RehearsalName rehearsal, IEnumerable<AvailabilityAlternative> availability, IEnumerable<AvailabilityAlternative> overridesAvailability)
    {
        var others = access.Where(entry => entry.Rehearsal.Key != rehearsal.Key);
        IReadOnlyList<AvailabilityAlternative> selecting = [.. availability];
        IReadOnlyList<AvailabilityAlternative> overriding = [.. overridesAvailability];
        return selecting.Count == 0 && overriding.Count == 0
            ? [.. others]
            : [.. others.Append(new RehearsalAccessDeclaration(rehearsal, selecting, overriding)).OrderBy(entry => entry.Rehearsal.Key, StringComparer.Ordinal)];
    }

    static IEnumerable<T> Put<T>(IEnumerable<T> items, T item, Func<T, string> key) =>
        [.. items.Where(existing => key(existing) != key(item)).Append(item).OrderBy(key, StringComparer.Ordinal)];

    static IEnumerable<T> Without<T>(IEnumerable<T> items, string removed, Func<T, string> key) =>
        [.. items.Where(existing => key(existing) != removed)];

    static IEnumerable<DeclaredItem> Listed(DeclaredItem? item) => item is null ? [] : [item];

    static string AudienceKey(AudienceDeclaration audience) => audience.Name.Value;

    static string BlockKey(AvailabilityBlockDeclaration block) => block.Name;

    static string GateKey(GateDeclaration gate) => gate.Target;

    static string ValueKey(ContextValueDeclaration value) => KeyOf(value.Scope, value.Name);

    static string KeyOf(string scope, string name) => $"{scope}\n{name}";

    static string PersonaKey(PersonaDeclaration persona) => persona.Name;

    static string RehearsalKey(RehearsalDeclaration rehearsal) => rehearsal.Name.Key;

    static class Reducing
    {
        public static ProductAvailability Change(
            ProductAvailability? current,
            EventContext context,
            EnvironmentName environment,
            Func<EnvironmentAvailability, EnvironmentAvailability> change,
            DeclaredItem? added = null,
            DeclaredItem? removed = null,
            DeclaredItem? changed = null)
        {
            var state = current ?? new(new Product(context.EventSourceId.Value), [], []);
            var before = state.Environments.FirstOrDefault(declared => declared.Environment == environment) ?? EnvironmentAvailability.Nothing(environment);
            var after = change(before) with { DeclaredAt = context.Occurred };
            return state with
            {
                Environments = [.. state.Environments.Where(declared => declared.Environment != environment).Append(after).OrderBy(declared => declared.Environment.Value, StringComparer.Ordinal)],
                Changes = added is null && removed is null && changed is null
                    ? state.Changes
                    : [.. state.Changes, new ProductAvailabilityChange(environment, context.Occurred, Listed(added), Listed(removed), Listed(changed))]
            };
        }
    }
}
