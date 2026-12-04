// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink;

public class when_the_chronicle_is_shared_by_products : a_sink
{
    protected override UnderstudyReporting? Reporting => new()
    {
        EventStore = "Direct",
        Routes = [new() { EventStores = ["Studio", "StudioAdmin"], EventStore = "Studio" }]
    };

    static UnderstudyFact Taken(string eventStore) => new(
        $"UnderstudyBackupTaken:shared/{eventStore}/Default/20260315T110000Z",
        nameof(UnderstudyBackupTaken),
        new UnderstudyBackupTaken("shared", $"shared/{eventStore}/Default/20260315T110000Z", eventStore, "Default", DateTimeOffset.UnixEpoch, ["Events"], 1),
        false);

    void Establish() => _cluster.AddSecret(UnderstudySamples.Production(false).Status.ConnectionSecretName, "connectionString", "chronicle://secret");

    async Task Because()
    {
        await _sink.PublishAsync(_understudy, Taken("StudioAdmin"), CancellationToken.None);
        await _sink.PublishAsync(_understudy, Taken("Direct"), CancellationToken.None);
        await _sink.PublishAsync(_understudy, new("BackupFailed:job", nameof(BackupFailed), new BackupFailed("shared", "op", DateTimeOffset.UnixEpoch, "backup", "x"), true), CancellationToken.None);
    }

    [Fact] void should_report_an_event_store_to_the_outbox_of_its_product() => _outboxes.Opened.Take(2).Select(opened => opened.EventStore).ShouldEqual(["Studio", "Direct"]);
    [Fact] void should_report_what_is_about_no_event_store_to_every_destination() => _outboxes.Opened.Skip(2).Select(opened => opened.EventStore).ShouldContainOnly(["Direct", "Studio"]);
    [Fact] void should_append_each_fact_once_per_destination() => _outboxes.Appended.Count.ShouldEqual(4);
}
#endif
