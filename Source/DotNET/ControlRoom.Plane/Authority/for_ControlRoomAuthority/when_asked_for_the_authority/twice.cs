// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.when_asked_for_the_authority;

public class twice : given.a_control_room_authority
{
    string _first;
    string _fromAnotherProcess;

    void Because()
    {
        _first = ControlRoomChain.Fingerprint(_authority.GetAuthority());
        using var another = new ControlRoomAuthority(_keys, new HostControlRoomEventStores(_eventStore), Microsoft.Extensions.Options.Options.Create(Plane), _time);
        _fromAnotherProcess = ControlRoomChain.Fingerprint(another.GetAuthority());
    }

    [Fact] void should_keep_the_same_authority_in_every_process() => _fromAnotherProcess.ShouldEqual(_first);
    [Fact] void should_have_made_it_with_its_key() => _authority.GetAuthority().HasPrivateKey.ShouldBeTrue();
}
#endif
