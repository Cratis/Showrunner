// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Rehearsals;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter;

[Collection(a_reporter.MetricsCollection.Name)]
public class when_a_rehearsal_passes : a_reporter
{
    const string Production = "rehearsal-passed-fixture";
    const string BackupId = "rehearsal-passed-fixture/Studio/acme/20260315T120000Z";

    string[] _lines;

    async Task Because()
    {
        await _reporter.RehearsalPassedAsync(_understudy, Production, "rehearsal-1", BackupId, _reportedAt, CancellationToken.None);
        _lines = Lines(Production);
    }

    [Fact] void should_publish_the_passed_rehearsal() => _sink.Facts.Single().ShouldEqual(new UnderstudyFact("RehearsalPassed:rehearsal-1", "RehearsalPassed", new RehearsalPassed(Production, "rehearsal-1", BackupId, _reportedAt), false));
    [Fact] void should_count_the_passed_rehearsal() => _lines.Single(line => line.StartsWith("showrunner_understudy_rehearsals_total{", StringComparison.Ordinal)).ShouldEqual($"showrunner_understudy_rehearsals_total{{outcome=\"passed\",production=\"{Production}\"}} 1");
    [Fact] void should_report_the_rehearsal_as_passing() => Gauge(_lines).ShouldEqual($"showrunner_understudy_rehearsal_passing{{production=\"{Production}\"}} 1");
}
#endif
