// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_logging_who_a_request_was_run_for : Specification
{
    string _id;
    string _again;
    string _other;

    void Because()
    {
        _id = ControlRoomDispatcher.AuditId("ola.nordmann@example.com");
        _again = ControlRoomDispatcher.AuditId("ola.nordmann@example.com");
        _other = ControlRoomDispatcher.AuditId("kari.nordmann@example.com");
    }

    [Fact] void should_not_contain_the_subject() => _id.ShouldNotContain("nordmann");
    [Fact] void should_be_short() => _id.Length.ShouldEqual(12);
    [Fact] void should_be_the_same_for_the_same_subject() => _again.ShouldEqual(_id);
    [Fact] void should_differ_between_subjects() => _other.ShouldNotEqual(_id);
}
#endif
