// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Authoring.Roles;

/// <summary>
/// The roles a product declares in each environment, and what its commands and queries require, built from what the product reported.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environments">What each environment declares, ordered by environment name.</param>
[ReadModel]
public record ProductRoles(Product Product, IEnumerable<EnvironmentRoles> Environments)
{
    /// <summary>
    /// Observes the roles a product declares.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/>.</param>
    /// <returns>An observable of the roles the product reported; it holds one item once the product has reported.</returns>
    [Authorize(Policy = GuestListAuthoring.Policy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductRoles>> ForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductRoles>(roles => roles.Product == product);

    /// <summary>
    /// Takes a role the product declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(RoleDeclared @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Roles = Put(environment.Roles, new(@event.Name, @event.Description, @event.Carries, @event.OperatorOnly)) });

    /// <summary>
    /// Takes a role the product declares differently.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(RoleChanged @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Roles = Put(environment.Roles, new(@event.Name, @event.Description, @event.Carries, @event.OperatorOnly)) });

    /// <summary>
    /// Takes a role the product no longer declares.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(RoleNoLongerDeclared @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Roles = [.. environment.Roles.Where(role => role.Name != @event.Name)] });

    /// <summary>
    /// Takes an operation the product reports.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(OperationRolesDeclared @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Operations = Put(environment.Operations, new(@event.Kind, @event.Name, @event.Roles, @event.Policies, @event.Scopes, @event.AllowsAnonymous)) });

    /// <summary>
    /// Takes an operation the product reports differently.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(OperationRolesChanged @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Operations = Put(environment.Operations, new(@event.Kind, @event.Name, @event.Roles, @event.Policies, @event.Scopes, @event.AllowsAnonymous)) });

    /// <summary>
    /// Takes an operation the product no longer reports.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductRoles Reduce(OperationRolesNoLongerDeclared @event, ProductRoles? current, EventContext context) =>
        Reducing.Change(current, context, @event.Environment, environment => environment with { Operations = [.. environment.Operations.Where(operation => operation.Kind != @event.Kind || operation.Name != @event.Name)] });

    static IEnumerable<RoleEntry> Put(IEnumerable<RoleEntry> roles, RoleEntry role) =>
        [.. roles.Where(existing => existing.Name != role.Name).Append(role).OrderBy(entry => entry.Name.Value, StringComparer.Ordinal)];

    static IEnumerable<OperationEntry> Put(IEnumerable<OperationEntry> operations, OperationEntry operation) =>
        [.. operations.Where(existing => existing.Kind != operation.Kind || existing.Name != operation.Name).Append(operation).OrderBy(entry => entry.Kind, StringComparer.Ordinal).ThenBy(entry => entry.Name, StringComparer.Ordinal)];

    static class Reducing
    {
        public static ProductRoles Change(ProductRoles? current, EventContext context, EnvironmentName environment, Func<EnvironmentRoles, EnvironmentRoles> change)
        {
            var state = current ?? new(new Product(context.EventSourceId.Value), []);
            var before = state.Environments.FirstOrDefault(declared => declared.Environment == environment) ?? new(environment, context.Occurred, [], []);
            var after = change(before) with { DeclaredAt = context.Occurred };
            return state with
            {
                Environments = [.. state.Environments.Where(declared => declared.Environment != environment).Append(after).OrderBy(declared => declared.Environment.Value, StringComparer.Ordinal)]
            };
        }
    }
}
