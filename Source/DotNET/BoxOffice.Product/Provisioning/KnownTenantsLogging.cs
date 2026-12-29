// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

internal static partial class KnownTenantsLogging
{
    [LoggerMessage(LogLevel.Debug, "The offering names no operator, so the tenants the product has are not reported")]
    internal static partial void NoOperatorToReportTo(this ILogger<KnownTenantsReporter> logger);

    [LoggerMessage(LogLevel.Information, "Reported the {Count} tenants the product has to the operator")]
    internal static partial void Reported(this ILogger<KnownTenantsReporter> logger, int count);

    [LoggerMessage(LogLevel.Warning, "The tenants the product has could not be reported to the operator; it tries again at the next round")]
    internal static partial void RoundFailed(this ILogger<KnownTenantsWorker> logger, Exception exception);
}
