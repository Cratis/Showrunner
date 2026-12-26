// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Publishes which systems an environment runs (its onboarding lobby, its Cratis Identity) to the outbox the watchdog reports through, so
/// the operator of the environment finds them without being told. Only a change is published.
/// </summary>
/// <param name="resources">The <see cref="IClusterResources"/> to read the environment from.</param>
/// <param name="outboxes">The <see cref="IUnderstudyOutboxes"/> to publish through.</param>
public class SystemsPublisher(IClusterResources resources, IUnderstudyOutboxes outboxes)
{
    /// <summary>
    /// Finds what the environment runs and publishes what changed since last time.
    /// </summary>
    /// <param name="settings">The <see cref="WatchdogSettings"/>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of facts published.</returns>
    public async Task<int> PublishAsync(WatchdogSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Reporting is not { } reporting)
        {
            return 0;
        }

        var performances = await resources.ListPerformancesAsync(reporting.ProductionNamespace, cancellationToken);
        var identityDeployed = await resources.AnyDeploymentLabelledAsync(reporting.ProductionNamespace, DetectedSystems.IdentityLabel, DetectedSystems.IdentityValue, cancellationToken);
        var found = SystemsDetection.Detect(performances, reporting.ProductionName, identityDeployed);
        var published = DetectedSystems.Parse(await resources.GetConfigMapValueAsync(settings.Namespace, settings.SystemsConfigMap, DetectedSystems.Key, cancellationToken));
        var (facts, state) = SystemsDiff.Compute(found, published);
        if (facts.Count == 0)
        {
            return 0;
        }

        await using (var outbox = await new ReportingOutbox(resources, outboxes).OpenAsync(reporting, cancellationToken))
        {
            foreach (var fact in facts)
            {
                await outbox.AppendOnceAsync(settings.Name, fact.Payload, fact.IdempotencyKey, reporting.OperatorAudience, cancellationToken);
            }
        }

        // Remembered only after everything was appended: a crash in between repeats the appends, which are by name and so happen once.
        await resources.ApplyAsync(
            new V1ConfigMap
            {
                ApiVersion = "v1",
                Kind = "ConfigMap",
                Metadata = new V1ObjectMeta
                {
                    Name = settings.SystemsConfigMap,
                    NamespaceProperty = settings.Namespace,
                    Labels = new Dictionary<string, string>(StringComparer.Ordinal) { [WatchdogWorkload.Label] = settings.ResourceName }
                },
                Data = new Dictionary<string, string>(StringComparer.Ordinal) { [DetectedSystems.Key] = state.ToJson() }
            },
            cancellationToken);
        return facts.Count;
    }
}
