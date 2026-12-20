// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Watchdog.Report;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Publishes what changed in the watchdog's report as facts in the outbox of an event store. It reads the report the job left, compares it with what it has
/// published, appends the difference and remembers it. A pass that finds nothing new opens no connection and appends nothing.
/// </summary>
/// <param name="resources">The cluster resources, for the ConfigMaps and the connection Secret.</param>
/// <param name="outboxes">Opens the outbox of an event store.</param>
/// <param name="timeProvider">The clock.</param>
public class WatchdogPublisher(IClusterResources resources, IUnderstudyOutboxes outboxes, TimeProvider timeProvider)
{
    /// <summary>
    /// Publishes what changed.
    /// </summary>
    /// <param name="settings">The settings of the watchdog.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of facts published.</returns>
    /// <exception cref="InvalidOperationException">The Production the facts go through has no connection yet.</exception>
    public async Task<int> PublishAsync(WatchdogSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Reporting is not { } reporting)
        {
            return 0;
        }

        var report = WatchdogReportJson.Parse(await resources.GetConfigMapValueAsync(settings.Namespace, settings.StateConfigMap, WatchdogReport.Key, cancellationToken));
        var published = WatchdogPublished.Parse(await resources.GetConfigMapValueAsync(settings.Namespace, settings.PublishedConfigMap, WatchdogPublished.Key, cancellationToken));
        var (facts, state) = WatchdogDiff.Compute(settings.Name, report, published, timeProvider.GetUtcNow(), settings.Interval);
        if (facts.Count == 0)
        {
            // The records hold dictionaries, which compare by reference, so the text is what says whether anything changed.
            if (state.ToJson() != published.ToJson())
            {
                await RememberAsync(settings, state, cancellationToken);
            }

            return 0;
        }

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

        using var validatedConnection = ChronicleConnectionLease.ForProduction(connection, authority);
        await using (var outbox = await outboxes.OpenAsync(validatedConnection.ConnectionString, reporting.EventStore, reporting.Namespace, cancellationToken))
        {
            foreach (var fact in facts)
            {
                await outbox.AppendOnceAsync(settings.Name, fact.Payload, fact.IdempotencyKey, reporting.OperatorAudience, cancellationToken);
            }
        }

        // Remembered only after everything was appended: a crash in between repeats the appends, which are by name and so happen once.
        await RememberAsync(settings, state, cancellationToken);
        return facts.Count;
    }

    Task RememberAsync(WatchdogSettings settings, WatchdogPublished state, CancellationToken cancellationToken) =>
        resources.ApplyAsync(
            new V1ConfigMap
            {
                ApiVersion = "v1",
                Kind = "ConfigMap",
                Metadata = new V1ObjectMeta
                {
                    Name = settings.PublishedConfigMap,
                    NamespaceProperty = settings.Namespace,
                    Labels = new Dictionary<string, string>(StringComparer.Ordinal) { [WatchdogWorkload.Label] = settings.ResourceName }
                },
                Data = new Dictionary<string, string>(StringComparer.Ordinal) { [WatchdogPublished.Key] = state.ToJson() }
            },
            cancellationToken);
}
