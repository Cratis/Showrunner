// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Roles;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for reporting the roles a product declares to its operator.
/// </summary>
public static class GuestListRolesServiceCollectionExtensions
{
    /// <summary>
    /// Reports the roles the product declares, and what its commands and queries require, to the operator, one fact per change,
    /// when the host starts. Call <c>AddGuestList</c> as well.
    /// </summary>
    /// <remarks>
    /// The roles come from the <see cref="IDeclaredRoles"/> the host registered before this call. Without one, they come from the
    /// authorization manifest of Cratis Arc: roles declared as types, with <c>[DeclareRole]</c> and with the builder, and the roles
    /// every command and query names. Reporting never waits for Chronicle and never stops the host.
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddGuestListRoles(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDeclaredRoles, ArcDeclaredRoles>();
        services.TryAddSingleton<RoleReporter>();
        services.AddHostedService<RoleReportingService>();
        return services;
    }
}
