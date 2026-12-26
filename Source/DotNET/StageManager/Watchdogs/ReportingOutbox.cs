// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Opens the outbox a watchdog reports to, through the Chronicle client the Production registered for the operator.
/// </summary>
/// <param name="resources">The <see cref="IClusterResources"/> to read the connection from.</param>
/// <param name="outboxes">The <see cref="IUnderstudyOutboxes"/> that opens the outbox.</param>
public class ReportingOutbox(IClusterResources resources, IUnderstudyOutboxes outboxes)
{
    /// <summary>
    /// Opens the outbox.
    /// </summary>
    /// <param name="reporting">Where the watchdog reports.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outbox, which closes the connection when it is disposed.</returns>
    /// <exception cref="InvalidOperationException">When the Production has not registered the operator's Chronicle client, or has no connection or certificate authority to reach it by.</exception>
    public async Task<IUnderstudyOutbox> OpenAsync(WatchdogReporting reporting, CancellationToken cancellationToken)
    {
        var secret = await resources.GetProductionOperatorConnectionSecretNameAsync(reporting.ProductionNamespace, reporting.ProductionName, cancellationToken)
            ?? throw new InvalidOperationException("the Production the watchdog reports through has not registered the operator's Chronicle client yet");
        var connection = await resources.GetSecretValueAsync(reporting.ProductionNamespace, secret, ProductionSecretReference.DefaultKey, cancellationToken)
            ?? throw new InvalidOperationException("the connection Secret of the Production has no connection string");

        var names = new ProductionNames(reporting.ProductionName, reporting.ProductionNamespace);
        var authority = await resources.GetSecretValueAsync(names.Namespace, names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(authority))
        {
            throw new InvalidOperationException("the Production the watchdog reports through has no Chronicle certificate authority");
        }

#pragma warning disable CA2000 // The lease is owned by the outbox it is handed to, or disposed here when opening fails.
        var lease = ChronicleConnectionLease.ForProduction(connection, authority);
        try
        {
            return new Leased(await outboxes.OpenAsync(lease.ConnectionString, reporting.EventStore, reporting.Namespace, cancellationToken), lease);
        }
        catch
        {
            lease.Dispose();
            throw;
        }
#pragma warning restore CA2000
    }

    sealed class Leased(IUnderstudyOutbox outbox, IDisposable lease) : IUnderstudyOutbox
    {
        public Task AppendOnceAsync(string eventSourceId, object payload, string idempotencyKey, string audience, CancellationToken cancellationToken) =>
            outbox.AppendOnceAsync(eventSourceId, payload, idempotencyKey, audience, cancellationToken);

        public async ValueTask DisposeAsync()
        {
            await outbox.DisposeAsync();
            lease.Dispose();
        }
    }
}
