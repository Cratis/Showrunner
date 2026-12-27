// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_control_plane_puts_a_grant : a_control_room_with_grants
{
    TunnelFrame _stored;
    TunnelFrame _tooLong;
    TunnelFrame _agentWrites;
    TunnelFrame _notOffered;
    TunnelFrame _signedByAnother;
    TunnelFrame _tooMany;
    ControlRoomGrantResource _saved;

    ControlRoomGrantDefinition Definition(string id, string issuedBy, DateTimeOffset? notAfter, IReadOnlyList<ControlRoomGrantedCapability> capabilities) =>
        new(id, string.Empty, ControlRoomGrantKinds.Session, "session-1", "claude-code", "person", capabilities, notAfter, _now, issuedBy, string.Empty, "investigating");

    TunnelFrame Put(ControlRoomGrantDefinition definition, string id, System.Security.Cryptography.X509Certificates.X509Certificate2 signer = null)
    {
        var payload = ControlRoomJson.Write(new ControlRoomPutGrant(ControlRoomGrants.SignDefinition(definition, signer ?? _controlPlane)));
        return new()
        {
            Kind = TunnelFrameKind.Request,
            RequestId = id,
            Operation = ControlRoomOperations.PutGrant,
            Payload = payload,
            Grant = ControlRoomGrants.Sign(new("person", id, ControlRoomOperations.PutGrant, definition.Id, _now.AddMinutes(1), PayloadDigest: ControlRoomGrants.Digest(payload)), _controlPlane)
        };
    }

    async Task Because()
    {
        _cluster.SaveGrant(Arg.Any<ControlRoomGrantResource>(), Arg.Any<ControlRoom>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            _saved = call.Arg<ControlRoomGrantResource>();
            return _saved;
        });
        _cluster.ListGrants(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<ControlRoomGrantResource>());
        _cluster.GetGrant(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((ControlRoomGrantResource)null);
        _controlRoom.Spec.Capabilities =
        [
            new() { Capability = "pods.*", MaximumMinutes = 60, Holders = ["session"] },
            new() { Capability = "k8s.restart" },
            new() { Capability = "k8s.read" }
        ];

        _stored = await Handle(Put(Definition("g-new", "person", _now.AddMinutes(30), [new("pods.logs", "shop/*"), new("k8s.restart", "shop/web")]), "p-1"));
        _tooLong = await Handle(Put(Definition("g-long", "person", _now.AddHours(5), [new("pods.logs")]), "p-2"));
        _agentWrites = await Handle(Put(Definition("g-agent", "claude-code", null, [new("k8s.restart")]), "p-3"));
        _notOffered = await Handle(Put(Definition("g-vault", "person", null, [new("vault.unseal")]), "p-4"));
        _signedByAnother = await Handle(Put(Definition("g-other", "person", null, [new("pods.logs")]), "p-5", ControlRoomGrantsSigner()));

        _controlRoom.Spec.MaximumActiveGrants = 1;
        _cluster.ListGrants(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns([_saved]);
        _tooMany = await Handle(Put(Definition("g-second", "person", _now.AddMinutes(30), [new("pods.logs")]), "p-6"));
    }

    System.Security.Cryptography.X509Certificates.X509Certificate2 ControlRoomGrantsSigner()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        return new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=other", key, System.Security.Cryptography.HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    [Fact] void should_store_a_grant_inside_the_policy() => _stored.Kind.ShouldEqual(TunnelFrameKind.Response);
    [Fact] void should_keep_it_as_a_resource_named_by_its_id() => _saved.Metadata.Name.ShouldEqual("g-new");
    [Fact] void should_keep_what_it_gives() => _saved.Spec.Capabilities.Count.ShouldEqual(2);
    [Fact] void should_refuse_a_grant_that_lasts_longer_than_allowed() => _tooLong.ErrorCode.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_write_that_an_agent_decided() => _agentWrites.ErrorCode.ShouldEqual(ControlRoomErrors.WriteNeedsPerson);
    [Fact] void should_refuse_a_capability_it_does_not_offer() => _notOffered.ErrorCode.ShouldEqual(ControlRoomErrors.PolicyDenied);
    [Fact] void should_refuse_a_grant_the_control_plane_did_not_sign() => _signedByAnother.ErrorCode.ShouldEqual(ControlRoomErrors.InvalidRequest);
    [Fact] void should_refuse_more_active_grants_than_the_policy_allows() => _tooMany.ErrorCode.ShouldEqual(ControlRoomErrors.PolicyDenied);
}
#endif
