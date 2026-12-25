// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomDigest;

public class when_summarizing_findings : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
    ControlRoomDigest _forward;
    ControlRoomDigest _backward;
    ControlRoomDigest _worse;
    ControlRoomDigest _none;

    void Because()
    {
        var a = new ControlRoomFinding("pod:shop/web:CrashLoopBackOff", "Warning", _at);
        var b = new ControlRoomFinding("node:n1:disk", "Warning", _at.AddMinutes(5));
        _forward = ControlRoomDigest.Of([a, b]);
        _backward = ControlRoomDigest.Of([b, a with { FirstSeen = _at.AddDays(1) }]);
        _worse = ControlRoomDigest.Of([a with { Severity = "Critical" }, b]);
        _none = ControlRoomDigest.Of([]);
    }

    [Fact] void should_count_them() => _forward.Count.ShouldEqual(2);
    [Fact] void should_not_depend_on_their_order_or_when_they_were_first_seen() => _backward.Hash.ShouldEqual(_forward.Hash);
    [Fact] void should_change_when_a_severity_changes() => _worse.Hash.ShouldNotEqual(_forward.Hash);
    [Fact] void should_be_empty_for_no_findings() => _none.Count.ShouldEqual(0);
}
#endif
