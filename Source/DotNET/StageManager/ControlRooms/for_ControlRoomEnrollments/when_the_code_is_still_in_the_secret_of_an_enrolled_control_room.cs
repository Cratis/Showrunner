// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomEnrollments;

public class when_the_code_is_still_in_the_secret_of_an_enrolled_control_room : Specification
{
    IControlRoomCluster _cluster;
    ControlRoomEnrollmentState _state;

    async Task Because()
    {
        var now = DateTimeOffset.UtcNow;
        _cluster = Substitute.For<IControlRoomCluster>();
        Value(ControlRoomSecretKeys.Certificate, "cert");
        Value(ControlRoomSecretKeys.PrivateKey, "key");
        Value(ControlRoomSecretKeys.Authority, "authority");
        Value(ControlRoomSecretKeys.Identity, "spiffe://x/y");
        Value(ControlRoomSecretKeys.Serial, "01");
        Value(ControlRoomSecretKeys.Endpoint, "https://direct.example.com");
        Value(ControlRoomSecretKeys.IssuedAt, now.AddMinutes(-1).ToString("O"));
        Value(ControlRoomSecretKeys.NotAfter, now.AddHours(10).ToString("O"));
        _cluster.GetSecretValue("shop", "enrollment", ControlRoomSecretKeys.Code, Arg.Any<CancellationToken>()).Returns("cfe1.spent");

        var enrollments = new ControlRoomEnrollments(_cluster, new ControlRoomEnrollmentClient(TimeProvider.System), TimeProvider.System, NullLogger<ControlRoomEnrollments>.Instance);
        _state = await enrollments.Ensure(
            new()
            {
                Metadata = new() { Name = "direct", NamespaceProperty = "shop" },
                Spec = new() { Endpoint = "https://direct.example.com", EnrollmentSecretName = "enrollment" }
            },
            CancellationToken.None);
    }

    void Value(string key, string value) => _cluster.GetSecretValue("shop", "direct-tunnel", key, Arg.Any<CancellationToken>()).Returns(value);

    [Fact] void should_be_enrolled() => _state.Enrolled.ShouldBeTrue();
    [Fact] void should_remove_the_spent_code() => _cluster.Received(1).RemoveSecretKey("shop", "enrollment", ControlRoomSecretKeys.Code, Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>());
    [Fact] void should_leave_the_rest_of_the_secret_alone() => _cluster.DidNotReceive().WriteSecret("shop", "enrollment", Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<ControlRoom>(), Arg.Any<CancellationToken>());
}
#endif
