// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_SystemsPublisher;

public class when_a_lobby_is_found_and_the_pass_is_repeated : given.a_publisher
{
    int _first;
    int _second;

    async Task Because()
    {
        var performance = new Performance();
        performance.Metadata.Name = "app";
        performance.Spec.ProductionRef = new() { Name = "chronicle" };
        performance.Spec.Ingress.Enabled = true;
        performance.Spec.Ingress.Hosts = ["app.example"];
        performance.Spec.Onboarding.Enabled = true;
        _resources.ListPerformancesAsync("keldakraft", Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<Performance>>([performance]));

        var publisher = new SystemsPublisher(_resources, _outboxes);
        _first = await publisher.PublishAsync(_settings, CancellationToken.None);
        var remembered = _applied.Single().Data[DetectedSystems.Key];
        _resources.GetConfigMapValueAsync("showrunner", _settings.SystemsConfigMap, DetectedSystems.Key, Arg.Any<CancellationToken>()).Returns(Task.FromResult<string?>(remembered));
        _second = await publisher.PublishAsync(_settings, CancellationToken.None);
    }

    [Fact] void should_publish_the_lobby_to_the_operator_audience() => _outboxes.Appended.Select(_ => (_.Payload.GetType(), _.Audience)).ShouldContainOnly((typeof(LobbyDetected), "direct"));
    [Fact] void should_say_how_many_it_published() => _first.ShouldEqual(1);
    [Fact] void should_publish_nothing_the_second_time() => _second.ShouldEqual(0);
}
#endif
