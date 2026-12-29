// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Cratis.Showrunner.StageManager.ControlRooms.given;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomDispatcher;

public class when_the_control_plane_interrupts_a_request : a_control_room_with_grants
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task should_audit_only_an_interrupted_write_and_propagate_cancellation(bool write, bool auditFails)
    {
        using var cancellation = new CancellationTokenSource();
        var interrupted = new OperationCanceledException();
        _cluster.RestartDeployment("shop", "web", Arg.Any<CancellationToken>()).Returns(_ => Interrupt<bool>());
        _cluster.ListPods(Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ => Interrupt<(IReadOnlyList<ControlRoomPod> Pods, bool More)>());
        var attempts = new List<(string Outcome, bool WasLive, bool CouldCancel)>();
        _cluster.RecordGrantEvent(_grant, Arg.Any<string>(), "Request", Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var token = call.Arg<CancellationToken>();
            attempts.Add((call.ArgAt<string>(3), !token.IsCancellationRequested, token.CanBeCanceled));
            return auditFails ? Task.FromException(new OperationCanceledException()) : Task.CompletedTask;
        });
        var request = write
            ? GrantRequest(ControlRoomOperations.RestartDeployment, "shop/web", ControlRoomJson.Write(new RestartDeploymentRequest("shop", "web")))
            : GrantRequest(ControlRoomOperations.PodsList, "shop", ControlRoomJson.Write(new PodsListRequest("shop")));

        var failure = await Catch.Exception(() => _dispatcher.Handle(_controlRoom, request, _controlPlane, "1.0", cancellation.Token));

        ReferenceEquals(failure, interrupted).ShouldBeTrue();
        attempts.Count.ShouldEqual(write ? 1 : 0);
        if (write)
        {
            var attempt = attempts.Single();
            attempt.Outcome.ShouldContain("outcome=interrupted: result unknown");
            (attempt.WasLive && attempt.CouldCancel).ShouldBeTrue();
        }

        Task<T> Interrupt<T>()
        {
            cancellation.Cancel();
            return Task.FromException<T>(interrupted);
        }
    }
}
#endif
