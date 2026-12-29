// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

/// <summary>
/// Tells the operator which tenants the product has, at every round.
/// </summary>
/// <param name="reporter">The reporter.</param>
/// <param name="options">The Box Office options, which say how often a round is.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public class KnownTenantsWorker(KnownTenantsReporter reporter, IOptions<BoxOfficeOptions> options, TimeProvider time, ILogger<KnownTenantsWorker> logger) : BackgroundService
{
    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await reporter.Report(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.RoundFailed(exception);
            }

            try
            {
                await Task.Delay(options.Value.PollingInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
