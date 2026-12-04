// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;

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
    /// <inheritdoc/>
    public async Task PublishAsync(Understudy understudy, UnderstudyFact fact, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting is not { } reporting)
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

        await using var outbox = await outboxes.OpenAsync(connection, reporting.EventStore, string.IsNullOrWhiteSpace(reporting.Namespace) ? "Default" : reporting.Namespace, cancellationToken);
        await outbox.AppendOnceAsync(fact.Id, fact.Payload, fact.Id, reporting.OperatorAudience, cancellationToken);
        logger.FactAppended(fact.Type);
    }
}
