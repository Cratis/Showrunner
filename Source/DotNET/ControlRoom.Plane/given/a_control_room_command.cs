// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Claims;
using Cratis.Arc.Identity;
using Cratis.Showrunner.ControlRoom.Plane.Authority;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Enrolling;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane.given;

/// <summary>
/// A control room command run through the command pipeline by a person who may operate.
/// </summary>
/// <typeparam name="TCommand">The command.</typeparam>
[Collection(ChronicleSpecs.Collection)]
public class a_control_room_command<TCommand> : Specification
    where TCommand : class
{
    protected CommandScenario<TCommand> _scenario;
    protected CommandResult _result;
    protected IControlRoomSessions _sessions;
    protected string _environment;

    protected virtual ClaimsPrincipal Principal => Operators.Operator;

    void Establish()
    {
        _environment = "fossekall";
        _sessions = Substitute.For<IControlRoomSessions>();
        var authority = Substitute.For<IControlRoomAuthority>();
        using var root = ControlRoomCertificateAuthority.CreateAuthority("Specifications", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        authority.GetAuthority().Returns(new System.Security.Cryptography.X509Certificates.X509Certificate2(root.RawData));
        _scenario = new();
        _scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(Principal));
        _scenario.Services.AddArcAuthorizationPolicy<AdmitOperators>(ControlRoomPlane.Policy);
        _scenario.Services.AddSingleton(_sessions);
        _scenario.Services.AddTransient<ControlRoomOperator>();
        _scenario.Services.AddSingleton(new ControlRoomEnrollmentIssuer(authority, Substitute.For<IControlRoomEventStores>(), Options.Create(new ControlRoomPlaneOptions { Endpoint = "https://tunnel.example.com" }), new FixedTime()));
    }

    void Destroy() => _scenario.Dispose();

    protected void Given(params object[] events) => _scenario.Given.ForEventSource(_environment).Events(events);

    protected static ControlRoomEnrollmentCreated Created => new("fossekall.0123456789abcdef", "Fossekall", "hash", new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    protected static ControlRoomEnrollmentRedeemed Redeemed => new("fossekall.0123456789abcdef");

    protected static ControlRoomEnvironmentRevoked Revoked => new("lost the bundle");
}
#endif
