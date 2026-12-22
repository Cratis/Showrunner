// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorControlRoomSpec = Cratis.Showrunner.StageManager.ControlRooms.ControlRoomSpec;

namespace Cratis.Showrunner.StageManager.Pulumi.ControlRooms.for_ControlRoom;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_control_room_without_an_endpoint : Specification
{
    OperatorControlRoomSpec _spec;

    async Task Because()
    {
        var declared = await DeclaredResources.Run(() => _ = new ControlRoom(
            "control-room",
            new ControlRoomArgs { Name = "direct", Namespace = PulumiSpecs.Namespace }));
        _spec = declared.SpecOf<OperatorControlRoomSpec>("ControlRoom");
    }

    [Fact] void should_leave_the_endpoint_to_the_enrollment_code() => _spec.Endpoint.ShouldEqual(string.Empty);
    [Fact] void should_still_read_the_code_from_the_enrollment_secret() => _spec.EnrollmentSecretName.ShouldEqual("direct-enrollment");
}
#endif
