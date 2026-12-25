// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_ControlRoomAuthority.when_resolving_a_certificate;

public class of_an_environment_enrolled_again_after_it_was_revoked : given.a_control_room_authority
{
    string? _fromBeforeTheRevocation;
    string? _fromTheNewEnrollment;
    string? _neverRecorded;

    async Task Because()
    {
        using var before = Certificate();
        using var after = Certificate();
        using var unrecorded = Certificate();

        await Append(new ControlRoomEnrollmentRedeemed("fossekall.0123456789abcdef"));
        await Append(new ControlRoomCertificateIssued(before.SerialNumber, new DateTimeOffset(before.NotAfter)));
        await Append(new ControlRoomEnvironmentRevoked("its key was taken"));
        await Append(new ControlRoomEnrollmentRedeemed("fossekall.fedcba9876543210"));
        await Append(new ControlRoomCertificateIssued(after.SerialNumber, new DateTimeOffset(after.NotAfter)));

        _fromBeforeTheRevocation = await _authority.Resolve(before, CancellationToken.None);
        _fromTheNewEnrollment = await _authority.Resolve(after, CancellationToken.None);
        _neverRecorded = await _authority.Resolve(unrecorded, CancellationToken.None);
    }

    X509Certificate2 Certificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=anything", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var now = _time.GetUtcNow();
        return ControlRoomCertificateAuthority.IssueClient(_authority.GetAuthority(), request, "fossekall", now.AddMinutes(-5), now.AddHours(1));
    }

    [Fact] void should_refuse_the_certificate_from_before_the_revocation() => _fromBeforeTheRevocation.ShouldBeNull();
    [Fact] void should_know_the_certificate_of_the_new_enrollment() => _fromTheNewEnrollment.ShouldEqual("fossekall");
    [Fact] void should_refuse_a_certificate_that_was_never_recorded() => _neverRecorded.ShouldBeNull();
}
#endif
