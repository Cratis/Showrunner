// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.given;

public class a_signing_certificate : Specification
{
    protected X509Certificate2 _certificate;
    protected X509Certificate2 _otherCertificate;
    protected DateTimeOffset _now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    protected static X509Certificate2 Create()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=tunnel", key, HashAlgorithmName.SHA256);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    protected ControlRoomGrant Grant(DateTimeOffset? expires = null) => new("person", "request-1", ControlRoomOperations.RestartDeployment, "shop/web", expires ?? _now.AddMinutes(1));

    void Establish()
    {
        _certificate = Create();
        _otherCertificate = Create();
    }

    void Destroy()
    {
        _certificate.Dispose();
        _otherCertificate.Dispose();
    }
}
#endif
