// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Plane.given;
using Cratis.Showrunner.ControlRoom.Plane.Authority;
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling.for_ControlRoomEnrollmentIssuer;

public class when_making_an_enrollment : Specification
{
    FixedTime _time;
    ControlRoomEnrollmentCreated _created;
    IssuedEnrollment _issued;
    ControlRoomEnrollmentBundle _bundle;
    ControlRoomEnrollmentCode _code;
    string _fingerprint;

    void Establish() => _time = new();

    void Because()
    {
        var authority = Substitute.For<IControlRoomAuthority>();
        using var root = ControlRoomCertificateAuthority.CreateAuthority("Specifications", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        authority.GetAuthority().Returns(new System.Security.Cryptography.X509Certificates.X509Certificate2(root.RawData));
        _fingerprint = ControlRoomChain.Fingerprint(root);
        var issuer = new ControlRoomEnrollmentIssuer(authority, Substitute.For<IControlRoomEventStores>(), Options.Create(new ControlRoomPlaneOptions { Endpoint = "https://tunnel.example.com" }), _time);
        (_created, _issued) = issuer.Make("fossekall", "Fossekall", "cfe1.kernel");
        ControlRoomEnrollmentBundle.TryParse(_issued.Bundle, out _bundle);
        ControlRoomEnrollmentCode.TryParse(_bundle.ControlRoom, out _code);
    }

    [Fact] void should_carry_the_kernel_code() => _bundle.Kernel.ShouldEqual("cfe1.kernel");
    [Fact] void should_carry_the_tunnel_address() => _bundle.Tunnel.ShouldEqual("https://tunnel.example.com");
    [Fact] void should_name_the_authority_by_its_fingerprint() => _code.AuthorityFingerprint.ShouldEqual(_fingerprint);
    [Fact] void should_name_the_environment_in_the_enrollment_id() => _code.EnrollmentId.StartsWith("fossekall.", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_keep_the_secret_only_as_a_hash() => _created.SecretHash.ShouldEqual(ControlRoomSecrets.Hash(_code.Secret));
    [Fact] void should_not_keep_the_secret_in_the_event() => System.Text.Json.JsonSerializer.Serialize(_created).ShouldNotContain(_code.Secret);
    [Fact] void should_expire_after_the_lifetime() => _issued.ExpiresAt.ShouldEqual(_time.GetUtcNow() + TimeSpan.FromDays(1));
}
#endif
