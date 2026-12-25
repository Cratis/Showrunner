// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.Plane.for_ControlRoomListenerBoundary;

public class when_deciding_whether_a_request_is_answered : Specification
{
    const int Tunnel = 8443;
    const int Application = 8080;

    [Fact] void should_answer_the_tunnel_on_its_port() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Tunnel, "/cratis.showrunner.controlroom.Tunnel/Connect").ShouldBeTrue();
    [Fact] void should_answer_enrollment_on_the_tunnel_port() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Tunnel, "/federation/enrollment/redeem").ShouldBeTrue();
    [Fact] void should_not_answer_the_application_on_the_tunnel_port() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Tunnel, "/api/control-room/create-enrollment").ShouldBeFalse();
    [Fact] void should_not_answer_the_tunnel_on_the_application_port() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Application, "/cratis.showrunner.controlroom.Tunnel/Connect").ShouldBeFalse();
    [Fact] void should_not_answer_enrollment_on_the_application_port_whatever_its_casing() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Application, "/Federation/Enrollment/renew").ShouldBeFalse();
    [Fact] void should_answer_the_application_on_its_port() => ControlRoomListenerBoundary.RequestIsAllowed(Tunnel, Application, "/api/anything").ShouldBeTrue();
    [Fact] void should_leave_the_line_to_the_host_when_no_port_is_set() => ControlRoomListenerBoundary.RequestIsAllowed(0, Application, "/federation/enrollment/redeem").ShouldBeTrue();
}
#endif
