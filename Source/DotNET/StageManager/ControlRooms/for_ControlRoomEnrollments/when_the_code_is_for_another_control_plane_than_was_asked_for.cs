// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomEnrollments;

public class when_the_code_is_for_another_control_plane_than_was_asked_for : Specification
{
    IControlRoomCluster _cluster;
    ControlRoomEnrollmentState _state;

    async Task Because()
    {
        _cluster = Substitute.For<IControlRoomCluster>();
        _cluster.GetSecretValue("shop", "enrollment", ControlRoomSecretKeys.Code, Arg.Any<CancellationToken>())
            .Returns(new ControlRoomEnrollmentCode("https://attacker.example.net", "ab12", "shop.0011223344556677", "a-secret").Format());
        _cluster.GetSecretValue("shop", "enrollment", ControlRoomSecretKeys.Tunnel, Arg.Any<CancellationToken>()).Returns("https://tunnel.example.com");

        var enrollments = new ControlRoomEnrollments(_cluster, new ControlRoomEnrollmentClient(TimeProvider.System), TimeProvider.System, NullLogger<ControlRoomEnrollments>.Instance);
        _state = await enrollments.Ensure(
            new()
            {
                Metadata = new() { Name = "direct", NamespaceProperty = "shop" },
                Spec = new() { EnrollmentSecretName = "enrollment" }
            },
            CancellationToken.None);
    }

    [Fact] void should_not_be_enrolled() => _state.Enrolled.ShouldBeFalse();
    [Fact] void should_say_the_code_is_for_another_control_plane() => _state.Reason.ShouldEqual("UnexpectedAuthority");
    [Fact] void should_store_no_credentials() => _cluster.DidNotReceive().WriteSecret(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<ControlRoom>(), Arg.Any<CancellationToken>());
}
#endif
