// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Operations.Alerts;

namespace Cratis.Showrunner.WatchdogJob;

/// <summary>
/// The one channel of the job. The job tells nobody: it records what it found in a report, the operator publishes the changes as facts, and whoever is
/// notified is decided where those facts are read. The pipeline needs a channel to count an alert as delivered, so this one accepts it and does nothing.
/// </summary>
public sealed class RecordingChannel : IAlertChannel
{
    /// <inheritdoc/>
    public string Name => "report";

    /// <inheritdoc/>
    public Task Deliver(AlertNotification notification, CancellationToken cancellationToken) => Task.CompletedTask;
}
