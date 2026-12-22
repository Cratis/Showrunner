// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.when_asked_for_the_authority;

public class for_the_tunnel : given.a_control_room_authority
{
    System.Security.Cryptography.X509Certificates.X509Certificate2 _server;

    void Because() => _server = _authority.GetSigningCertificate();

    [Fact] void should_have_a_certificate_that_chains_to_the_authority() =>
        ControlRoomChain.ChainsTo(_server, _authority.GetAuthority(), _time.GetUtcNow(), ControlRoomChain.ServerAuthentication).ShouldBeTrue();
    [Fact] void should_be_the_same_certificate_while_it_is_good() => _authority.GetSigningCertificate().Thumbprint.ShouldEqual(_server.Thumbprint);
}
#endif
