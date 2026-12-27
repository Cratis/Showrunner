// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomChronicleVerbs;

public class when_classifying_a_command : Specification
{
    static readonly ControlRoomGrantedCapability[] _read = [new("chronicle.read")];
    static readonly ControlRoomGrantedCapability[] _write = [new("chronicle.write", "observers/Orders*")];
    ControlRoomChronicleCommand _list;
    ControlRoomChronicleCommand _replay;
    ControlRoomChronicleCommand _apps;
    ControlRoomChronicleCommand _shell;
    ControlRoomChronicleCommand _withOptions;
    string _replayUnderRead;
    string _replayUnderWrite;
    string _replayOfAnotherObserver;
    string _readUnderRead;
    string _unknownVerb;
    string _readUnderWriteOnly;

    void Because()
    {
        _list = ControlRoomChronicleVerbs.Classify(["observers", "list"]);
        _replay = ControlRoomChronicleVerbs.Classify(["observers", "replay", "OrdersObserver"]);
        _apps = ControlRoomChronicleVerbs.Classify(["applications", "add", "x"]);
        _shell = ControlRoomChronicleVerbs.Classify(["observers", "list;", "rm"]);
        _withOptions = ControlRoomChronicleVerbs.Classify(["--event-store", "shop", "observers", "replay", "OrdersObserver"]);
        _replayUnderRead = ControlRoomChronicleVerbs.Authorize(["observers", "replay", "OrdersObserver"], _read);
        _replayUnderWrite = ControlRoomChronicleVerbs.Authorize(["observers", "replay", "OrdersObserver"], _write);
        _replayOfAnotherObserver = ControlRoomChronicleVerbs.Authorize(["observers", "replay", "Payments"], _write);
        _readUnderRead = ControlRoomChronicleVerbs.Authorize(["observers", "failed-partitions"], _read);
        _unknownVerb = ControlRoomChronicleVerbs.Authorize(["applications", "add", "x"], [new("chronicle.*")]);
        _readUnderWriteOnly = ControlRoomChronicleVerbs.Authorize(["observers", "list"], _write);
    }

    [Fact] void should_know_a_read() => _list.Kind.ShouldEqual(ControlRoomChronicleKind.Read);
    [Fact] void should_know_a_write() => _replay.Kind.ShouldEqual(ControlRoomChronicleKind.Write);
    [Fact] void should_name_what_it_acts_on() => _replay.Subject.ShouldEqual("OrdersObserver");
    [Fact] void should_forbid_a_verb_it_does_not_know() => _apps.Kind.ShouldEqual(ControlRoomChronicleKind.Forbidden);
    [Fact] void should_forbid_shell_syntax() => _shell.Kind.ShouldEqual(ControlRoomChronicleKind.Forbidden);
    [Fact] void should_skip_options_and_their_values() => _withOptions.Kind.ShouldEqual(ControlRoomChronicleKind.Write);
    [Fact] void should_refuse_a_replay_under_the_read_capability() => _replayUnderRead.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_allow_a_replay_of_a_pinned_observer_under_the_write_capability() => _replayUnderWrite.ShouldEqual(string.Empty);
    [Fact] void should_refuse_a_replay_of_an_observer_the_grant_does_not_pin() => _replayOfAnotherObserver.ShouldEqual(ControlRoomErrors.TargetNotGranted);
    [Fact] void should_allow_a_read_under_the_read_capability() => _readUnderRead.ShouldEqual(string.Empty);
    [Fact] void should_refuse_a_verb_that_is_not_known_even_under_the_whole_family() => _unknownVerb.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
    [Fact] void should_refuse_a_read_under_a_grant_that_only_writes() => _readUnderWriteOnly.ShouldEqual(ControlRoomErrors.CapabilityNotGranted);
}
#endif
