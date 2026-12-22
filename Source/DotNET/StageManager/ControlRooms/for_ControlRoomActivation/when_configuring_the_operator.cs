// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomActivation;

public class when_configuring_the_operator : Specification
{
    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("invalid")]
    async Task should_leave_the_room_and_cluster_untouched_when_disabled(string? enabled)
    {
        var cluster = Substitute.For<IControlRoomCluster>();
        await using var services = Services(enabled, cluster);
        var room = Room();
        await services.GetRequiredService<ControlRoomController>().ReconcileAsync(room, CancellationToken.None);

        cluster.ReceivedCalls().ShouldBeEmpty();
        room.Status.Conditions.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("invalid")]
    async Task should_not_look_for_rooms_to_connect_when_disabled(string? enabled)
    {
        var cluster = Substitute.For<IControlRoomCluster>();
        var listed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        cluster.ListControlRooms(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            listed.TrySetResult();
            return new[] { Room() };
        });
        await using var services = Services(enabled, cluster);
        var tunnels = services.GetRequiredService<ControlRoomTunnels>();
        await tunnels.StartAsync(CancellationToken.None);
        try
        {
            await Task.WhenAny(tunnels.ExecuteTask!, listed.Task).WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            await tunnels.StopAsync(CancellationToken.None);
        }

        cluster.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    async Task should_report_the_enrollment_state_when_enabled()
    {
        var cluster = Substitute.For<IControlRoomCluster>();
        await using var services = Services("true", cluster);
        await services.GetRequiredService<ControlRoomController>().ReconcileAsync(Room(), CancellationToken.None);

        await cluster.Received(1).UpdateStatus(
            Arg.Is<ControlRoom>(room => room.Status.Conditions.Any(condition => condition.Type == ControlRoomConditions.Enrolled && condition.Reason == "NoCode")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    async Task should_look_for_rooms_to_connect_when_enabled()
    {
        var cluster = Substitute.For<IControlRoomCluster>();
        var listed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        cluster.ListControlRooms(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            listed.TrySetResult();
            return Array.Empty<ControlRoom>();
        });
        await using var services = Services("true", cluster);
        var tunnels = services.GetRequiredService<ControlRoomTunnels>();
        await tunnels.StartAsync(CancellationToken.None);
        try
        {
            await Task.WhenAny(tunnels.ExecuteTask!, listed.Task).WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            await tunnels.StopAsync(CancellationToken.None);
        }

        listed.Task.IsCompletedSuccessfully.ShouldBeTrue();
    }

    static ControlRoom Room() => new()
    {
        Metadata = new() { Name = "direct", NamespaceProperty = "shop" },
        Spec = new() { Endpoint = "https://tunnel.example.com", EnrollmentSecretName = "enrollment" }
    };

    static ServiceProvider Services(string? enabled, IControlRoomCluster cluster)
    {
        var configuration = new ConfigurationBuilder();
        if (enabled is not null)
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ControlRoom:Enabled"] = enabled });
        }

        return new ServiceCollection()
            .AddLogging()
            .AddSingleton(ControlRoomSettings.From(configuration.Build()))
            .AddSingleton(TimeProvider.System)
            .AddSingleton(cluster)
            .AddSingleton<ControlRoomEnrollmentClient>()
            .AddSingleton<ControlRoomEnrollments>()
            .AddSingleton<ControlRoomDispatcher>()
            .AddSingleton<ControlRoomTunnels>()
            .AddSingleton<ControlRoomController>()
            .BuildServiceProvider();
    }
}
#endif
