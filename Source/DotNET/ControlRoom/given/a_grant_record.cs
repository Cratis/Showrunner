// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.given;

public class a_grant_record : a_signing_certificate
{
    protected ControlRoomGrantDefinition _definition;

    protected ControlRoomGrantDefinition Definition(DateTimeOffset? notAfter = null, params ControlRoomGrantedCapability[] capabilities) => new(
        "g-1",
        "environment",
        ControlRoomGrantKinds.Session,
        "session-1",
        "claude-code",
        "person",
        capabilities.Length == 0 ? [new("pods.logs", "shop/*"), new("k8s.restart", "shop/web")] : capabilities,
        notAfter,
        _now.AddHours(-1),
        "person",
        string.Empty,
        "investigating");

    protected ControlRoomGrantRecord Record(string state = ControlRoomGrantKinds.Active, bool writeRevoked = false, DateTimeOffset? notAfter = null, params ControlRoomGrantedCapability[] capabilities) =>
        new(Definition(notAfter, capabilities), state, writeRevoked);

    protected ControlRoomGrant Proof(string grantId = "g-1") => new("person", "r-1", "pods.logs", "shop/web", _now.AddMinutes(1), GrantId: grantId, Actor: "claude-code", Session: "session-1");
}
#endif
