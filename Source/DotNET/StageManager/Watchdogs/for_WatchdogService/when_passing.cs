// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogService;

public class when_passing : Specification
{
    static WatchdogSettings Settings(string enabled) => WatchdogSettings.From(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Watchdog:Enabled"] = enabled, ["Watchdog:Interval"] = "10m", ["Watchdog:Image"] = "registry/watchdog:1" }).Build(),
        "showrunner");

    IClusterResources _whenOn = default!;
    IClusterResources _whenOff = default!;
    V1CronJob? _scheduled;

    async Task Because()
    {
        _whenOn = Substitute.For<IClusterResources>();
        _whenOn.When(resources => resources.ApplyAsync(Arg.Any<V1CronJob>(), Arg.Any<CancellationToken>())).Do(call => _scheduled = call.Arg<V1CronJob>());
        await Service(Settings("true"), _whenOn).PassAsync(CancellationToken.None);

        _whenOff = Substitute.For<IClusterResources>();
        var off = Service(Settings("false"), _whenOff);
        await off.PassAsync(CancellationToken.None);
        await off.PassAsync(CancellationToken.None);
    }

    static WatchdogService Service(WatchdogSettings settings, IClusterResources resources) => new(
        settings,
        resources,
        new WatchdogPublisher(resources, Substitute.For<IUnderstudyOutboxes>(), TimeProvider.System),
        new SystemsPublisher(resources, Substitute.For<IUnderstudyOutboxes>()),
        TimeProvider.System,
        Substitute.For<ILogger<WatchdogService>>());

    [Fact] void should_schedule_the_job_at_the_interval() => _scheduled!.Spec.Schedule.ShouldEqual("*/10 * * * *");
    [Fact] void should_run_the_image_it_is_told_in_the_namespace_of_the_operator() => (_scheduled!.Spec.JobTemplate.Spec.Template.Spec.Containers[0].Image, _scheduled.Metadata.NamespaceProperty).ShouldEqual(("registry/watchdog:1", "showrunner"));
    [Fact] void should_not_let_two_runs_overlap() => _scheduled!.Spec.ConcurrencyPolicy.ShouldEqual("Forbid");
    [Fact] void should_run_without_a_writable_file_system_or_privileges() => _scheduled!.Spec.JobTemplate.Spec.Template.Spec.Containers[0].SecurityContext.ShouldMatch(context => context.ReadOnlyRootFilesystem == true && context.AllowPrivilegeEscalation == false);
    [Fact] void should_remove_the_job_once_when_it_is_off() => _whenOff.Received(1).DeleteAsync<V1CronJob>("showrunner", "showrunner-watchdog", Arg.Any<CancellationToken>());
    [Fact] void should_schedule_nothing_when_it_is_off() => _whenOff.DidNotReceive().ApplyAsync(Arg.Any<V1CronJob>(), Arg.Any<CancellationToken>());
}
#endif
