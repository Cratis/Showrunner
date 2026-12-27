// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Works out what a product last reported about its roles from the facts in its outbox.
/// </summary>
public static class ReportedRoles
{
    /// <summary>
    /// Gets the type of every fact a product reports about its roles.
    /// </summary>
    public static IReadOnlyList<Type> Facts { get; } =
    [
        typeof(RoleDeclared),
        typeof(RoleChanged),
        typeof(RoleNoLongerDeclared),
        typeof(SystemOwnerRolesChanged),
        typeof(OperationRolesDeclared),
        typeof(OperationRolesChanged),
        typeof(OperationRolesNoLongerDeclared)
    ];

    /// <summary>
    /// Reads what was last reported for an environment. Facts of other environments, and anything that is not such a fact,
    /// are passed over.
    /// </summary>
    /// <param name="facts">The facts, oldest first.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>What was last reported.</returns>
    public static RoleDeclarations From(IEnumerable<object> facts, EnvironmentName environment)
    {
        var roles = new Dictionary<string, DeclaredRole>(StringComparer.Ordinal);
        var operations = new Dictionary<(string Kind, string Name), DeclaredOperation>();
        var owners = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            switch (fact)
            {
                case RoleDeclared declared when declared.Environment == environment:
                    roles[declared.Name.Value] = new(declared.Name, declared.Description, declared.Carries, declared.OperatorOnly);
                    break;
                case RoleChanged changed when changed.Environment == environment:
                    roles[changed.Name.Value] = new(changed.Name, changed.Description, changed.Carries, changed.OperatorOnly);
                    break;
                case RoleNoLongerDeclared gone when gone.Environment == environment:
                    roles.Remove(gone.Name.Value);
                    break;
                case SystemOwnerRolesChanged changed when changed.Environment == environment:
                    owners = [.. changed.Roles.Select(role => role.Value)];
                    break;
                case OperationRolesDeclared declared when declared.Environment == environment:
                    operations[(declared.Kind, declared.Name)] = new(declared.Kind, declared.Name, declared.Roles, declared.Policies, declared.Scopes, declared.AllowsAnonymous);
                    break;
                case OperationRolesChanged changed when changed.Environment == environment:
                    operations[(changed.Kind, changed.Name)] = new(changed.Kind, changed.Name, changed.Roles, changed.Policies, changed.Scopes, changed.AllowsAnonymous);
                    break;
                case OperationRolesNoLongerDeclared gone when gone.Environment == environment:
                    operations.Remove((gone.Kind, gone.Name));
                    break;
            }
        }

        return new([.. roles.Values.Select(role => role with { SystemOwner = owners.Contains(role.Name.Value) })], [.. operations.Values]);
    }
}
