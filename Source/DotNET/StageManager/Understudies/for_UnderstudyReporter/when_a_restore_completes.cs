// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter.given;
using Cratis.Showrunner.Understudy.Contracts.Restores;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporter;

[Collection(a_reporter.MetricsCollection.Name)]
public class when_a_restore_completes : a_reporter
{
    const string Production = "restore-completed-fixture";
    const string BackupId = "restore-completed-fixture/Studio/acme/20260315T120000Z";

    string[] _lines;

    async Task Because()
    {
        await _reporter.RestoreCompletedAsync(_understudy, Production, "restore-1", BackupId, _reportedAt, CancellationToken.None);
        _lines = Lines(Production);
        await _reporter.RestoreCompletedAsync(_understudy, Production, "restore-1", BackupId, _reportedAt, CancellationToken.None);
    }

    [Fact] void should_publish_the_restore_details() => _sink.Payloads<RestoreCompleted>().Distinct().Single().ShouldEqual(new RestoreCompleted(Production, "restore-1", BackupId, _reportedAt));
    [Fact] void should_name_the_fact_from_the_same_operation_on_redelivery() => _sink.Facts.Select(fact => (fact.Id, fact.Type)).Distinct().Single().ShouldEqual(("RestoreCompleted:restore-1", "RestoreCompleted"));
    [Fact] void should_not_show_it_as_a_warning() => _sink.Facts.Any(fact => fact.Warning).ShouldBeFalse();
    [Fact] void should_count_the_completed_restore() => _lines.ShouldContainOnly([$"showrunner_understudy_restores_total{{outcome=\"completed\",production=\"{Production}\"}} 1"]);
}
#endif
