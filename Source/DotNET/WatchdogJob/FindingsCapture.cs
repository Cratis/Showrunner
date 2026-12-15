// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.Link;

namespace Cratis.Showrunner.WatchdogJob;

/// <summary>
/// Remembers the findings a run confirmed, so the job can report them. The pipeline offers every run to a link; this one only listens.
/// </summary>
public sealed class FindingsCapture : IWatchdogLink
{
    /// <summary>
    /// Gets the findings the run confirmed, by key. Empty until the run has looked.
    /// </summary>
    public IReadOnlyDictionary<string, Finding> Findings { get; private set; } = new Dictionary<string, Finding>(StringComparer.Ordinal);

    /// <inheritdoc/>
    public Task Begin(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task Observe(IReadOnlyDictionary<string, Finding> findings, CancellationToken cancellationToken)
    {
        Findings = findings;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task End(CancellationToken cancellationToken) => Task.CompletedTask;
}
