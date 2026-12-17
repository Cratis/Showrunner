// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_PrometheusExporter;

public class when_another_meter_of_the_same_name_is_created : Specification
{
    const string Production = "metrics-spec-second-meter";

    UnderstudyMetrics _metrics;
    UnderstudyMetrics _other;
    PrometheusExporter _exporter;
    string _taken;

    void Establish()
    {
        _metrics = new();
        _exporter = new();
    }

    void Because()
    {
        _metrics.CountRun(Production, "backup", "taken");
        _metrics.CountRun(Production, "backup", "taken");
        _other = new();
        _taken = _exporter.Render().Split('\n').Single(line => line.Contains(Production, StringComparison.Ordinal) && line.Contains("outcome=\"taken\"", StringComparison.Ordinal));
    }

    void Destroy()
    {
        _exporter.Dispose();
        _other.Dispose();
        _metrics.Dispose();
    }

    [Fact] void should_keep_what_was_already_counted() => _taken.EndsWith(" 2", StringComparison.Ordinal).ShouldBeTrue();
}
#endif
