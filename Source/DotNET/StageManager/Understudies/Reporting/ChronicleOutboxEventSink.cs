// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.Understudy.Contracts.Backups;
using Cratis.Showrunner.Understudy.Contracts.Rehearsals;
using Cratis.Showrunner.Understudy.Contracts.Restores;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Publishes the facts of an Understudy to the outbox of the Chronicle it backs up, when the Understudy says where. The operator's link to that Chronicle carries
/// them on; this sink only appends, so it never needs a route into the cluster. A fact appended twice is recognized by its id and appended once.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="outboxes">Opens an outbox.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class ChronicleOutboxEventSink(IUnderstudyCluster cluster, IUnderstudyOutboxes outboxes, ILogger<ChronicleOutboxEventSink> logger) : IUnderstudyEventSink
{
    /// <summary>
    /// Gets the event store a fact is about.
    /// </summary>
    /// <param name="payload">The fact.</param>
    /// <returns>The event store, or empty when the fact is about none, such as a failed job.</returns>
    public static string EventStoreOf(object payload)
    {
        var backup = payload switch
        {
            UnderstudyBackupTaken taken => taken.BackupId.Value,
            BackupFilesListed listed => listed.BackupId.Value,
            BackupDownloaded downloaded => downloaded.BackupId.Value,
            RehearsalPassed passed => passed.BackupId.Value,
            RehearsalFailed failed => failed.BackupId.Value,
            RestoreCompleted completed => completed.BackupId.Value,
            RestoreFailed restoreFailed => restoreFailed.BackupId.Value,
            _ => string.Empty
        };

        // {production}/{eventStore}/{namespace}/{takenAt}
        var segments = backup.Split('/');
        return segments.Length >= 4 ? segments[1] : string.Empty;
    }

    /// <inheritdoc/>
    public async Task PublishAsync(Understudy understudy, UnderstudyFact fact, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting is not { } reporting)
        {
            return;
        }

        var destinations = reporting.DestinationsFor(EventStoreOf(fact.Payload));
        if (destinations.Count == 0)
        {
            return;
        }

        var @namespace = understudy.Metadata.NamespaceProperty;
        var production = understudy.Spec.Target?.ToProduction(@namespace) ?? await cluster.GetProductionAsync(@namespace, understudy.Spec.ProductionRef, cancellationToken)
            ?? throw new InvalidOperationException("The Production to report to does not exist.");
        var connection = string.IsNullOrEmpty(production.Status?.ConnectionSecretName)
            ? null
            : await cluster.GetSecretValueAsync(@namespace, production.Status.ConnectionSecretName, ProductionSecretReference.DefaultKey, cancellationToken);
        if (string.IsNullOrEmpty(connection))
        {
            // Not reported is not lost: the reporter publishes again on the next pass until a sink takes the fact.
            throw new InvalidOperationException("The connection of the Chronicle to report to cannot be read.");
        }

        foreach (var destination in destinations)
        {
            await using var outbox = await outboxes.OpenAsync(connection, destination.EventStore, destination.Namespace, cancellationToken);
            await outbox.AppendOnceAsync(fact.Id, fact.Payload, fact.Id, destination.OperatorAudience, cancellationToken);
        }

        logger.FactAppended(fact.Type);
    }
}
