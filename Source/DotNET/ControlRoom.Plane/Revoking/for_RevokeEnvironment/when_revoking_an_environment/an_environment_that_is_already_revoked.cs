// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;

namespace Cratis.Showrunner.ControlRoom.Plane.Revoking.for_RevokeEnvironment.when_revoking_an_environment;

public class an_environment_that_is_already_revoked : a_control_room_command<RevokeEnvironment>
{
    void Establish() => Given(Created, Redeemed, Revoked);

    async Task Because() => _result = await _scenario.Execute(new RevokeEnvironment(_environment, "again"));

    [Fact] void should_refuse_it() => _result.ShouldHaveValidationErrors();
}
#endif
