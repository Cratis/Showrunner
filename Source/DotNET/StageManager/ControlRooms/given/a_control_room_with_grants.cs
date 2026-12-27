// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.given;

public class a_control_room_with_grants : a_control_room_dispatcher
{
    protected ControlRoomGrantResource _grant;

    protected TunnelFrame GrantRequest(string operation, string target = "", byte[] payload = null, string grantId = "g-1", string requestId = "r-1") => new()
    {
        Kind = TunnelFrameKind.Request,
        RequestId = requestId,
        Operation = operation,
        Payload = payload ?? [],
        Grant = ControlRoomGrants.Sign(new("person", requestId, operation, target, _now.AddMinutes(1), GrantId: grantId, Actor: "claude-code", Session: "session-1"), _controlPlane)
    };

    protected ControlRoomGrantResource Resource(string state = ControlRoomGrantKinds.Active, DateTimeOffset? notAfter = null, params ControlRoomGrantedCapability[] capabilities)
    {
        var definition = new ControlRoomGrantDefinition(
            "g-1",
            string.Empty,
            ControlRoomGrantKinds.Session,
            "session-1",
            "claude-code",
            "person",
            capabilities.Length == 0 ? [new("pods.list"), new("pods.logs", "shop/*"), new("k8s.events", "shop"), new("k8s.restart", "shop/web")] : capabilities,
            notAfter,
            _now.AddHours(-1),
            "person",
            string.Empty,
            "investigating");
        var resource = new ControlRoomGrantResource { Metadata = new() { Name = "g-1", NamespaceProperty = "shop" }, Status = new() { State = state } };
        ControlRoomGrantMapping.Fill(resource, "direct", definition, string.Empty);
        return resource;
    }

    protected void Hold(ControlRoomGrantResource grant)
    {
        _grant = grant;
        _cluster.GetGrant(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(grant);
        _cluster.ListGrants(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns([grant]);
    }

    void Establish()
    {
        _controlRoom.Spec.Capabilities =
        [
            new() { Capability = "pods.*" },
            new() { Capability = "k8s.*" },
            new() { Capability = "env.*" },
            new() { Capability = "grants.*" }
        ];
        _cluster.ListPods(Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns((new List<ControlRoomPod> { new("shop", "web-1", "Running", 0, "node-1") }, false));
        _cluster.ReadPodLog("shop", "web-1", string.Empty, Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns("start\nconnecting mongodb://admin:hunter2pass@mongo.shop.svc/shop\nAuthorization: Bearer abc123.def456\ndone");
        Hold(Resource());
    }
}
#endif
