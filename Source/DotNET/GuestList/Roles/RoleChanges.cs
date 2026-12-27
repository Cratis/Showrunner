// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Works out the facts that tell the operator what changed between two sets of declarations.
/// </summary>
public static class RoleChanges
{
    /// <summary>
    /// Compares what a product last reported with what it declares now. A role or an operation that is new is declared, one that
    /// is declared differently is changed and one that is gone is no longer declared. Each is compared on its own, and
    /// declaring the same things in another order is not a change.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="last">What was last reported.</param>
    /// <param name="current">What the product declares now.</param>
    /// <returns>The facts, in a fixed order.</returns>
    public static IReadOnlyList<object> Between(Product product, EnvironmentName environment, RoleDeclarations last, RoleDeclarations current)
    {
        var changes = new List<object>();
        var before = Roles(last);
        var now = Roles(current);
        foreach (var role in now.Values)
        {
            if (!before.TryGetValue(role.Name.Value, out var existing))
            {
                changes.Add(new RoleDeclared(product, environment, role.Name, role.Description, role.Carries, role.OperatorOnly));
            }
            else if (!SameRole(existing, role))
            {
                changes.Add(new RoleChanged(product, environment, role.Name, role.Description, role.Carries, role.OperatorOnly));
            }
        }

        changes.AddRange(before.Values.Where(role => !now.ContainsKey(role.Name.Value)).Select(role => new RoleNoLongerDeclared(product, environment, role.Name)));

        var ownersBefore = SystemOwners(before);
        var ownersNow = SystemOwners(now);
        if (!ownersBefore.SequenceEqual(ownersNow))
        {
            changes.Add(new SystemOwnerRolesChanged(product, environment, ownersNow));
        }

        var operationsBefore = Operations(last);
        var operationsNow = Operations(current);
        foreach (var operation in operationsNow.Values)
        {
            if (!operationsBefore.TryGetValue((operation.Kind, operation.Name), out var existing))
            {
                changes.Add(new OperationRolesDeclared(product, environment, operation.Kind, operation.Name, operation.Roles, operation.Policies, operation.Scopes, operation.AllowsAnonymous));
            }
            else if (!SameOperation(existing, operation))
            {
                changes.Add(new OperationRolesChanged(product, environment, operation.Kind, operation.Name, operation.Roles, operation.Policies, operation.Scopes, operation.AllowsAnonymous));
            }
        }

        changes.AddRange(operationsBefore.Values
            .Where(operation => !operationsNow.ContainsKey((operation.Kind, operation.Name)))
            .Select(operation => new OperationRolesNoLongerDeclared(product, environment, operation.Kind, operation.Name)));
        return changes;
    }

    static SortedDictionary<string, DeclaredRole> Roles(RoleDeclarations declarations)
    {
        var roles = new SortedDictionary<string, DeclaredRole>(StringComparer.Ordinal);
        foreach (var role in declarations.Roles.Where(role => !string.IsNullOrWhiteSpace(role.Name.Value)))
        {
            roles[role.Name.Value] = role with { Description = role.Description ?? string.Empty, Carries = Ordered(role.Carries) };
        }

        return roles;
    }

    static SortedDictionary<(string Kind, string Name), DeclaredOperation> Operations(RoleDeclarations declarations)
    {
        var operations = new SortedDictionary<(string Kind, string Name), DeclaredOperation>();
        foreach (var operation in declarations.Operations.Where(operation => !string.IsNullOrWhiteSpace(operation.Name)))
        {
            operations[(operation.Kind, operation.Name)] = operation with
            {
                Roles = Ordered(operation.Roles),
                Policies = [.. operation.Policies.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
                Scopes = [.. operation.Scopes.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]
            };
        }

        return operations;
    }

    static RoleName[] SystemOwners(SortedDictionary<string, DeclaredRole> roles) =>
        [.. roles.Values.Where(role => role.SystemOwner).Select(role => role.Name)];

    static RoleName[] Ordered(IEnumerable<RoleName> roles) =>
        [.. roles.Distinct().OrderBy(role => role.Value, StringComparer.Ordinal)];

    static bool SameRole(DeclaredRole a, DeclaredRole b) =>
        a.Description == b.Description && a.OperatorOnly == b.OperatorOnly && a.Carries.SequenceEqual(b.Carries);

    static bool SameOperation(DeclaredOperation a, DeclaredOperation b) =>
        a.AllowsAnonymous == b.AllowsAnonymous &&
        a.Roles.SequenceEqual(b.Roles) &&
        a.Policies.SequenceEqual(b.Policies, StringComparer.Ordinal) &&
        a.Scopes.SequenceEqual(b.Scopes, StringComparer.Ordinal);
}
