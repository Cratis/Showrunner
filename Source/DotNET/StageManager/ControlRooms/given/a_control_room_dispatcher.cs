// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.ControlRooms.given;

public class a_control_room_dispatcher : Specification
{
    protected X509Certificate2 _controlPlane;
    protected IControlRoomCluster _cluster;
    protected ControlRoomDispatcher _dispatcher;
    protected ControlRoomGrantRegistry _registry;
    protected ControlRoomGrantReporter _reporter;
    protected ControlRoomGrantStore _store;
    protected IControlRoomToolRunner _toolRunner;
    protected TimeProvider _time;
    protected ControlRoom _controlRoom;
    protected DateTimeOffset _now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    protected TunnelFrame Request(string operation, string target = "", byte[] payload = null, bool signed = true, string requestId = "r-1") => new()
    {
        Kind = TunnelFrameKind.Request,
        RequestId = requestId,
        Operation = operation,
        Payload = payload ?? [],
        Grant = signed ? ControlRoomGrants.Sign(new("person", requestId, operation, target, _now.AddMinutes(1)), _controlPlane) : string.Empty
    };

    protected Task<TunnelFrame> Handle(TunnelFrame request) => _dispatcher.Handle(_controlRoom, request, _controlPlane, "1.0", CancellationToken.None);

    void Establish()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        _controlPlane = new CertificateRequest("CN=tunnel", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _cluster = Substitute.For<IControlRoomCluster>();
        _cluster.ListWorkloads(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns([new ControlRoomWorkload("shop", "web", "Deployment", 2, 2)]);
        _cluster.RestartDeployment(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        _time = Substitute.For<TimeProvider>();
        _time.GetUtcNow().Returns(_now);
        _registry = new(_time);
        _reporter = new();
        _store = new(_cluster, _registry, _reporter, _time);
        _toolRunner = Substitute.For<IControlRoomToolRunner>();
        var describer = new ControlRoomDescriber(_cluster, _toolRunner);
        _dispatcher = new(_cluster, _store, _registry, new ControlRoomCapabilityPlanner(_cluster, _store, describer), _time, NullLogger<ControlRoomDispatcher>.Instance);
        _controlRoom = new()
        {
            Metadata = new() { Name = "direct", NamespaceProperty = "shop" },
            Spec = new() { Endpoint = "https://tunnel.example.com", AllowedOperations = [ControlRoomOperations.Status, ControlRoomOperations.RestartDeployment] }
        };
    }

    void Destroy() => _controlPlane.Dispose();
}
#endif
