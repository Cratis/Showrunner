// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.given;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.when_resolving_an_identity;

public class an_environment_that_was_revoked : given.a_control_room_authority
{
    string? _resolved;

    async Task Because()
    {
        await Append(new ControlRoomEnrollmentRedeemed("fossekall.0123456789abcdef"));
        await Append(new ControlRoomEnvironmentRevoked("lost"));
        _resolved = await _authority.Resolve("fossekall", CancellationToken.None);
    }

    [Fact] void should_not_know_it() => _resolved.ShouldBeNull();
}
#endif
