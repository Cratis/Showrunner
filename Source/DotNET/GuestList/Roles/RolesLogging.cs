// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.GuestList.Roles;

internal static partial class RolesLogging
{
    [LoggerMessage(LogLevel.Information, "Reported {Facts} change(s) to the roles product '{Product}' declares in environment '{Environment}'")]
    internal static partial void RolesReported(this ILogger<RoleReporter> logger, Product product, string environment, int facts);

    [LoggerMessage(LogLevel.Debug, "The roles product '{Product}' declares are what was last reported; nothing to report")]
    internal static partial void RolesUnchanged(this ILogger<RoleReporter> logger, Product product);

    [LoggerMessage(LogLevel.Debug, "Product '{Product}' declares no roles; nothing to report")]
    internal static partial void NoRolesDeclared(this ILogger<RoleReporter> logger, Product product);

    [LoggerMessage(LogLevel.Warning, "Could not report the roles the product declares; trying again soon")]
    internal static partial void ReportingFailed(this ILogger<RoleReportingService> logger, Exception exception);
}
