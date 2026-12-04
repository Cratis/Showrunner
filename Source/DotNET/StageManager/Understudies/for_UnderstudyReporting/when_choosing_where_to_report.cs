// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReporting;

public class when_choosing_where_to_report : Specification
{
    UnderstudyReporting _reporting;

    void Establish() => _reporting = new()
    {
        EventStore = "Direct",
        InboxSequence = "inbox-direct",
        TransferHost = "direct.example",
        Routes =
        [
            new() { EventStores = ["Studio", "StudioAdmin"], EventStore = "Studio", InboxSequence = "inbox-direct", TransferHost = "direct.example" },
            new() { EventStores = ["KeldaKraft"], EventStore = "KeldaKraft", InboxSequence = "inbox-direct", TransferHost = "direct.example" }
        ]
    };

    [Fact] void should_send_an_event_store_of_a_route_to_that_route() => _reporting.DestinationsFor("StudioAdmin").Select(destination => destination.EventStore).ShouldContainOnly(["Studio"]);
    [Fact] void should_send_another_route_to_its_own() => _reporting.DestinationsFor("KeldaKraft").Select(destination => destination.EventStore).ShouldContainOnly(["KeldaKraft"]);
    [Fact] void should_send_an_event_store_no_route_names_to_the_default() => _reporting.DestinationsFor("Direct").Select(destination => destination.EventStore).ShouldContainOnly(["Direct"]);
    [Fact] void should_send_what_is_about_no_event_store_to_every_destination() => _reporting.DestinationsFor(string.Empty).Select(destination => destination.EventStore).ShouldContainOnly(["Direct", "Studio", "KeldaKraft"]);
    [Fact] void should_treat_the_placeholder_for_no_event_store_the_same() => _reporting.DestinationsFor("_").Count.ShouldEqual(3);
}
#endif
