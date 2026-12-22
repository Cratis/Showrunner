// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorControlRoomSpec = Cratis.Showrunner.StageManager.ControlRooms.ControlRoomSpec;

namespace Cratis.Showrunner.StageManager.Pulumi.ControlRooms.for_ControlRoom;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_control_room : Specification
{
    DeclaredResources _declared;
    OperatorControlRoomSpec _spec;

    async Task Because()
    {
        _declared = await DeclaredResources.Run(() => _ = new ControlRoom(
            "control-room",
            new ControlRoomArgs
            {
                Name = "direct",
                Namespace = PulumiSpecs.Namespace,
                Endpoint = "https://tunnel.example.com",
                EnrollmentWriter = "app",
            }));
        _spec = _declared.SpecOf<OperatorControlRoomSpec>("ControlRoom");
    }

    [Fact] void should_declare_the_control_room_in_the_namespace() => _declared.Custom("ControlRoom").KubernetesNamespace.ShouldEqual(PulumiSpecs.Namespace);
    [Fact] void should_connect_out_to_the_control_plane() => _spec.Endpoint.ShouldEqual("https://tunnel.example.com");
    [Fact] void should_read_the_code_from_the_secret_the_connection_page_writes() => _spec.EnrollmentSecretName.ShouldEqual("direct-enrollment");
    [Fact] void should_allow_status_and_restart_only() => _spec.AllowedOperations.ShouldContainOnly("status", "restart-deployment");
    [Fact] void should_declare_the_empty_secret() => _declared.Secret("direct-enrollment").ShouldNotBeNull();
    [Fact] void should_let_the_application_write_that_one_secret() => _declared.OfType("kubernetes:rbac.authorization.k8s.io/v1:Role").Count.ShouldEqual(1);
}
#endif
