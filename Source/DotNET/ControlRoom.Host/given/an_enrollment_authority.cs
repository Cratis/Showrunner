// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host.given;

public class an_enrollment_authority : Specification
{
    protected const string Identity = "spiffe://direct/environment/shop";
    protected X509Certificate2 _root;
    protected IControlRoomAuthority _authority;
    protected IControlRoomEnrollments _enrollments;
    protected ControlRoomEnrollmentAuthority _enrollment;
    protected DateTimeOffset _now = DateTimeOffset.UtcNow;

    protected static byte[] Request()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return new CertificateRequest("CN=anything", key, HashAlgorithmName.SHA256).CreateSigningRequest();
    }

    void Establish()
    {
        _root = ControlRoomCertificateAuthority.CreateAuthority("test", _now.AddDays(-1), _now.AddDays(30));
        _authority = Substitute.For<IControlRoomAuthority>();
        _authority.GetAuthority().Returns(_root);
        _authority.Resolve(Identity, Arg.Any<CancellationToken>()).Returns("shop");
        _enrollments = Substitute.For<IControlRoomEnrollments>();
        _enrollments.Claim(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((string)null);
        _enrollments.Claim("one", "secret", Arg.Any<CancellationToken>()).Returns(Identity);
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(_now);
        _enrollment = new(_authority, _enrollments, ControlRoomAuthorityOptions.For("https://direct.example.com"), time);
    }

    void Destroy() => _root.Dispose();
}
#endif
