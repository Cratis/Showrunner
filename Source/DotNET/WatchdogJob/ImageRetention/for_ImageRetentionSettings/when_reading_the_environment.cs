// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_ImageRetentionSettings;

public class when_reading_the_environment : Specification
{
    static Dictionary<string, string> With(params (string Name, string Value)[] values) => values.ToDictionary(value => value.Name, value => value.Value);

    ImageRetentionSettings _defaults = default!;
    ImageRetentionSettings _given = default!;
    Exception? _without_node;
    Exception? _keeping_none;
    Exception? _bad_interval;

    void Because()
    {
        _defaults = ImageRetentionSettings.FromEnvironment(With(("NODE_NAME", "n1")));
        _given = ImageRetentionSettings.FromEnvironment(With(("NODE_NAME", "n1"), ("IMAGE_RETENTION_KEEP", "3"), ("IMAGE_RETENTION_INTERVAL", "2h"), ("IMAGE_RETENTION_DRY_RUN", "true")));
        _without_node = Catch.Exception(() => ImageRetentionSettings.FromEnvironment(With()));
        _keeping_none = Catch.Exception(() => ImageRetentionSettings.FromEnvironment(With(("NODE_NAME", "n1"), ("IMAGE_RETENTION_KEEP", "0"))));
        _bad_interval = Catch.Exception(() => ImageRetentionSettings.FromEnvironment(With(("NODE_NAME", "n1"), ("IMAGE_RETENTION_INTERVAL", "soon"))));
    }

    [Fact] void should_keep_the_current_and_the_previous_version_by_default() => _defaults.Keep.ShouldEqual(2);
    [Fact] void should_look_every_ten_minutes_by_default() => _defaults.Interval.ShouldEqual(TimeSpan.FromMinutes(10));
    [Fact] void should_remove_for_real_by_default() => _defaults.DryRun.ShouldBeFalse();
    [Fact] void should_read_what_the_chart_gives() => (_given.Keep, _given.Interval, _given.DryRun).ShouldEqual((3, TimeSpan.FromHours(2), true));
    [Fact] void should_refuse_to_run_without_knowing_its_node() => _without_node.ShouldBeOfExactType<InvalidOperationException>();
    [Fact] void should_refuse_to_keep_no_version_at_all() => _keeping_none.ShouldBeOfExactType<InvalidOperationException>();
    [Fact] void should_refuse_an_interval_it_cannot_read() => _bad_interval.ShouldBeOfExactType<InvalidOperationException>();
}
#endif
