// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter.given;

public abstract class a_reporter : Specification
{
    protected static readonly DateTimeOffset _reportedAt = new(2026, 3, 15, 12, 30, 0, TimeSpan.Zero);

    protected RecordingEventSink _sink;
    protected UnderstudyReporter _reporter;
    protected Understudy _understudy;
    UnderstudyMetrics _metrics;
    PrometheusExporter _exporter;

    protected static string Gauge(string[] lines) => lines.Single(line => line.StartsWith("showrunner_understudy_rehearsal_passing{", StringComparison.Ordinal));

    protected string[] Lines(string production) => _exporter.Render().Split('\n')
        .Where(line => line.Contains($"production=\"{production}\"", StringComparison.Ordinal))
        .ToArray();

    void Establish()
    {
        _metrics = new();
        _exporter = new();
        _sink = new();
        _reporter = new([_sink], _metrics);
        _understudy = UnderstudySamples.Understudy(UnderstudySamples.Spec());
    }

    void Destroy()
    {
        _exporter.Dispose();
        _metrics.Dispose();
    }

    // Publishing another same-named instrument resets the exporter's samples even if its Production label differs.
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class MetricsCollection
    {
        public const string Name = "Understudy reporter metrics";
    }
}
#endif
