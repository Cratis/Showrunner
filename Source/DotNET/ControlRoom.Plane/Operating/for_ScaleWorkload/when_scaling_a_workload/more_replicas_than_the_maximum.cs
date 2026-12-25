// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating.for_ScaleWorkload.when_scaling_a_workload;

public class more_replicas_than_the_maximum : a_control_room_command<ScaleWorkload>
{
    void Establish() => Given(Created, Redeemed);

    async Task Because() => _result = await _scenario.Execute(new ScaleWorkload(_environment, "keldakraft", "core", 500));

    [Fact] void should_refuse_it() => _result.ShouldHaveValidationErrors();
    [Fact] void should_not_ask_the_environment() => _sessions.DidNotReceiveWithAnyArgs().Send(default!, default!, default);
}
#endif
