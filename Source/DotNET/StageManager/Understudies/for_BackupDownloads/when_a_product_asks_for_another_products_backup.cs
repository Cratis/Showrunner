// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Downloads;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads;

/// <summary>
/// One Chronicle holds the event stores of several products, each connected on its own. A product's request, however it is worded, can only fetch backups of the event stores it owns.
/// </summary>
public class when_a_product_asks_for_another_products_backup : Specification
{
    UnderstudyReporting _reporting;
    ReportDestination _studio;
    ReportDestination _kelda;
    ReportDestination _default;

    static CatalogEntry Backup(string? eventStore) => new(
        new(BackupManifest.CurrentSchemaVersion, "shared", eventStore, "Default", new DateTimeOffset(2026, 3, 15, 11, 0, 0, TimeSpan.Zero), "1.0.0", new RetentionPolicy(), []),
        "shared/x/Default/20260315T110000Z/manifest.json",
        new(true, []));

    void Establish()
    {
        _reporting = new()
        {
            EventStore = "Direct",
            InboxSequence = "inbox",
            TransferHost = "direct.example",
            Routes =
            [
                new() { EventStores = ["Studio"], EventStore = "Studio", InboxSequence = "inbox", TransferHost = "direct.example" },
                new() { EventStores = ["KeldaKraft"], EventStore = "KeldaKraft", InboxSequence = "inbox", TransferHost = "direct.example" }
            ]
        };
        _studio = _reporting.Routes[0].ToDestination();
        _kelda = _reporting.Routes[1].ToDestination();
        _default = _reporting.DestinationsFor("Direct").Single();
    }

    [Fact] void should_let_a_product_have_its_own_backup() => BackupDownloads.Owns(_reporting, _studio, Backup("Studio")).ShouldBeTrue();
    [Fact] void should_not_let_it_have_another_products_backup() => BackupDownloads.Owns(_reporting, _studio, Backup("KeldaKraft")).ShouldBeFalse();
    [Fact] void should_not_let_it_have_what_the_default_owns() => BackupDownloads.Owns(_reporting, _studio, Backup("Direct")).ShouldBeFalse();
    [Fact] void should_not_let_it_have_a_backup_of_no_event_store() => BackupDownloads.Owns(_reporting, _studio, Backup(null)).ShouldBeFalse();
    [Fact] void should_let_the_default_have_what_no_route_claims() => BackupDownloads.Owns(_reporting, _default, Backup("Direct")).ShouldBeTrue();
    [Fact] void should_let_the_default_have_a_backup_of_no_event_store() => BackupDownloads.Owns(_reporting, _default, Backup(null)).ShouldBeTrue();
    [Fact] void should_not_let_the_default_have_what_a_route_claims() => BackupDownloads.Owns(_reporting, _default, Backup("Studio")).ShouldBeFalse();
}
#endif
