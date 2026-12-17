// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Rehearsals;
using Cratis.Showrunner.Understudy.Contracts.Restores;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink;

public class when_routing_restore_and_rehearsal_facts : Specification
{
    const string BackupId = "ledger/Studio/acme/20260315T120000Z";
    static readonly DateTimeOffset _reportedAt = new(2026, 3, 15, 12, 30, 0, TimeSpan.Zero);

    [Fact] void should_route_a_restore_by_the_event_store_of_its_backup() => ChronicleOutboxEventSink.EventStoreOf(new RestoreCompleted("ledger", "restore-1", BackupId, _reportedAt)).ShouldEqual("Studio");
    [Fact] void should_route_a_rehearsal_by_the_event_store_of_its_backup() => ChronicleOutboxEventSink.EventStoreOf(new RehearsalFailed("ledger", "rehearsal-1", BackupId, _reportedAt, "Rehearsal verification failed.")).ShouldEqual("Studio");
}
#endif
