// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host.for_ControlRoomCertificateAuthority;

public class when_issuing_for_the_name_of_an_environment : Specification
{
    const string Environment = "d1-651db74d6b1d58d9-g20";

    X509Certificate2 _root;
    X509Certificate2 _issued;
    X509Certificate2 _byUri;

    void Because()
    {
        var now = DateTimeOffset.UtcNow;
        _root = ControlRoomCertificateAuthority.CreateAuthority("authority", now.AddDays(-1), now.AddDays(30));
        _issued = ControlRoomCertificateAuthority.IssueClient(_root, Request(), Environment, now.AddMinutes(-5), now.AddHours(1));
        _byUri = ControlRoomCertificateAuthority.IssueClient(_root, Request(), "spiffe://direct/environment/shop", now.AddMinutes(-5), now.AddHours(1));
    }

    void Destroy()
    {
        _root.Dispose();
        _issued.Dispose();
        _byUri.Dispose();
    }

    [Fact] void should_issue_the_certificate() => _issued.ShouldNotBeNull();
    [Fact] void should_carry_the_name_as_the_identity() => ControlRoomChain.GetIdentity(_issued).ShouldEqual(Environment);
    [Fact] void should_keep_an_identity_that_is_a_uri_as_it_is() => ControlRoomChain.GetIdentity(_byUri).ShouldEqual("spiffe://direct/environment/shop");

    static byte[] Request()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
    }
}
#endif
