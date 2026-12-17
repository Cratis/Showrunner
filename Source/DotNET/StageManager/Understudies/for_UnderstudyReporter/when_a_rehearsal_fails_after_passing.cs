// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Rehearsals;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter;

[Collection(a_reporter.MetricsCollection.Name)]
public class when_a_rehearsal_fails_after_passing : a_reporter
{
    const string Production = "rehearsal-failed-fixture";
    const string BackupId = "rehearsal-failed-fixture/Studio/acme/20260315T120000Z";
    const string Reason = "Rehearsal verification failed.";

    string[] _lines;

    async Task Because()
    {
        await _reporter.RehearsalPassedAsync(_understudy, Production, "rehearsal-1", BackupId, _reportedAt.AddMinutes(-1), CancellationToken.None);
        await _reporter.RehearsalFailedAsync(_understudy, Production, "rehearsal-2", BackupId, _reportedAt, Reason, CancellationToken.None);
        _lines = Lines(Production);
    }

    [Fact] void should_publish_the_rehearsal_failure_as_a_warning() => _sink.Facts.Single(fact => fact.Type == "RehearsalFailed").ShouldEqual(new UnderstudyFact("RehearsalFailed:rehearsal-2", "RehearsalFailed", new RehearsalFailed(Production, "rehearsal-2", BackupId, _reportedAt, Reason), true));
    [Fact] void should_report_the_rehearsal_as_not_passing() => Gauge(_lines).ShouldEqual($"showrunner_understudy_rehearsal_passing{{production=\"{Production}\"}} 0");
    [Fact] void should_count_each_outcome_apart_without_extra_labels() => _lines.Where(line => line.StartsWith("showrunner_understudy_rehearsals_total{", StringComparison.Ordinal)).ShouldContainOnly([
        $"showrunner_understudy_rehearsals_total{{outcome=\"passed\",production=\"{Production}\"}} 1",
        $"showrunner_understudy_rehearsals_total{{outcome=\"failed\",production=\"{Production}\"}} 1"]);
}
#endif
