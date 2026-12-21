// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.ControlRoom.Host.given;

public class a_control_room_with_sessions : Specification
{
    protected X509Certificate2 _signing;
    protected IControlRoomAuthority _authority;
    protected ControlRoomSessions _sessions;
    protected DateTimeOffset _now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    internal ControlRoomSession Open(string environment = "env-1") =>
        _sessions.Open(environment, "spiffe://chronicle/customer/x/kernel/" + environment, new ControlRoomHello("1.0", "showrunner", [ControlRoomOperations.Status]));

    void Establish()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        _signing = new CertificateRequest("CN=tunnel", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _authority = Substitute.For<IControlRoomAuthority>();
        _authority.GetSigningCertificate().Returns(_signing);
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(_now);
        _sessions = new(_authority, time);
    }

    void Destroy() => _signing.Dispose();
}
#endif
