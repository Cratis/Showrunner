// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Restores;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter;

[Collection(a_reporter.MetricsCollection.Name)]
public class when_a_restore_fails : a_reporter
{
    const string Production = "restore-failed-fixture";
    const string BackupId = "restore-failed-fixture/Studio/acme/20260315T120000Z";
    const string Reason = "Restore verification failed.";

    string[] _lines;

    async Task Because()
    {
        await _reporter.RestoreFailedAsync(_understudy, Production, "restore-2", BackupId, _reportedAt, Reason, CancellationToken.None);
        _lines = Lines(Production);
    }

    [Fact] void should_publish_the_restore_failure_with_the_reason_as_a_warning() => _sink.Facts.Single().ShouldEqual(new UnderstudyFact("RestoreFailed:restore-2", "RestoreFailed", new RestoreFailed(Production, "restore-2", BackupId, _reportedAt, Reason), true));
    [Fact] void should_count_the_failed_restore() => _lines.ShouldContainOnly([$"showrunner_understudy_restores_total{{outcome=\"failed\",production=\"{Production}\"}} 1"]);
}
#endif
