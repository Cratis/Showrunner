// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Plane.Granting;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.ControlRoom.Plane.given;

/// <summary>
/// A command that changes a grant, run through the command pipeline against an environment whose tunnel is open.
/// </summary>
/// <typeparam name="TCommand">The command.</typeparam>
public class a_grant_command<TCommand> : a_control_room_command<TCommand>
    where TCommand : class
{
    protected const string GrantId = "g-7f3a";
    protected X509Certificate2 _signing;
    protected List<ControlRoomRequest> _requests;
    protected ControlRoomAnswer _answer = new(true, string.Empty, default);

    protected static ControlRoomGrantedCapability[] Logs => [new("pods.logs", "shop/*")];

    protected static ControlRoomGrantedCapability[] Restart => [new("k8s.restart", "shop/web")];

    protected ControlRoomGrantIssued Issued(params ControlRoomGrantedCapability[] capabilities) =>
        new(_environment, "session", "session-1", "claude-code", "an-operator", capabilities.Length == 0 ? Logs : capabilities, false, DateTimeOffset.UtcNow.AddHours(2), "an-operator", string.Empty, "investigating");

    void Establish()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        _signing = new CertificateRequest("CN=tunnel", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var authority = Substitute.For<IControlRoomAuthority>();
        authority.GetSigningCertificate().Returns(_signing);
        _sessions.Get(_environment).Returns(new ControlRoomSessionInfo(_environment, "spiffe://environment", new ControlRoomHello("1.0", "showrunner", [], ControlRoomContract.Revision), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        _requests = [];
        _sessions.Send(_environment, Arg.Do<ControlRoomRequest>(_requests.Add), Arg.Any<CancellationToken>()).Returns(_ => _answer);
        _scenario.Services.AddSingleton(new ControlRoomGrantSigner(_sessions, authority));
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Services.AddSingleton(new ControlRoomChannelHub(_sessions));
    }

    void Destroy() => _signing.Dispose();

    protected void GivenGrant(params object[] events)
    {
        Given(Created, Redeemed);
        _scenario.Given.ForEventSource(GrantId).Events(events);
    }
}
#endif
