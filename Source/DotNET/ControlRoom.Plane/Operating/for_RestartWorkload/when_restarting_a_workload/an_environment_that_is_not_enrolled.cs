// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating.for_RestartWorkload.when_restarting_a_workload;

public class an_environment_that_is_not_enrolled : a_control_room_command<RestartWorkload>
{
    void Establish() => Given(Created);

    async Task Because() => _result = await _scenario.Execute(new RestartWorkload(_environment, "keldakraft", "core"));

    [Fact] void should_refuse_it() => _result.ShouldHaveValidationErrors();
    [Fact] void should_not_ask_the_environment() => _sessions.DidNotReceiveWithAnyArgs().Send(default!, default!, default);
}
#endif
