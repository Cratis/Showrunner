// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using Cratis.Showrunner.GuestList.Contracts.Roles;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Represents an <see cref="IDeclaredRoles"/> that reads the authorization manifest of Cratis Arc.
/// </summary>
/// <remarks>
/// The manifest is found by name, as GuestList finds the rehearsal of a request, so the same build works with an Arc that has
/// the manifest (25.61.0 and later) and with one that has not: without it nothing is declared. Roles declared as types
/// (<c>Role</c>), with <c>[DeclareRole]</c> and with the builder are in the manifest, with the roles every command and query names.
/// </remarks>
/// <param name="services">The <see cref="IServiceProvider"/> the manifest is resolved from.</param>
public class ArcDeclaredRoles(IServiceProvider services) : IDeclaredRoles
{
    const string ManifestType = "Cratis.Arc.Authorization.IAuthorizationManifest";

    /// <inheritdoc/>
    public RoleDeclarations Current
    {
        get
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(ManifestType, false)).FirstOrDefault(type => type is not null);
            if (type is null || services.GetService(type) is not { } manifest || type.GetProperty("Current")?.GetValue(manifest) is not { } current)
            {
                return RoleDeclarations.Empty;
            }

            return new(
                Items(current, "Roles").Select(role => new DeclaredRole(
                    Text(role, "Name"),
                    Text(role, "Description"),
                    Texts(role, "Carries").Select(name => new RoleName(name)),
                    Flag(role, "OperatorOnly"),
                    Flag(role, "SystemOwner"))),
                Items(current, "Operations").Select(operation => new DeclaredOperation(
                    Text(operation, "Kind"),
                    Text(operation, "Name"),
                    Texts(operation, "Roles").Select(name => new RoleName(name)),
                    Texts(operation, "Policies"),
                    Texts(operation, "Scopes"),
                    Flag(operation, "AllowsAnonymous"))));
        }
    }

    static object[] Items(object source, string property) =>
        source.GetType().GetProperty(property)?.GetValue(source) is IEnumerable items ? items.Cast<object>().ToArray() : [];

    static string Text(object source, string property) =>
        source.GetType().GetProperty(property)?.GetValue(source)?.ToString() ?? string.Empty;

    static string[] Texts(object source, string property) =>
        source.GetType().GetProperty(property)?.GetValue(source) is IEnumerable items ? items.Cast<object>().Select(item => item.ToString() ?? string.Empty).ToArray() : [];

    static bool Flag(object source, string property) =>
        source.GetType().GetProperty(property)?.GetValue(source) is true;
}
