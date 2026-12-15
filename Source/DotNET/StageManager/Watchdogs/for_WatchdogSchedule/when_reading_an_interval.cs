// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Watchdogs.for_WatchdogSchedule;

public class when_reading_an_interval : Specification
{
    [Theory]
    [InlineData("5m", "*/5 * * * *")]
    [InlineData("1m", "*/1 * * * *")]
    [InlineData("59m", "*/59 * * * *")]
    [InlineData("2h", "0 */2 * * *")]
    [InlineData("23H", "0 */23 * * *")]
    void should_turn_an_interval_into_a_schedule(string text, string cron)
    {
        WatchdogSchedule.TryParse(text, out var interval).ShouldBeTrue();
        WatchdogSchedule.CronOf(interval).ShouldEqual(cron);
    }

    [Theory]
    [InlineData("")]
    [InlineData("m")]
    [InlineData("0m")]
    [InlineData("60m")]
    [InlineData("24h")]
    [InlineData("-5m")]
    [InlineData("90s")]
    [InlineData("5")]
    void should_refuse_what_a_schedule_cannot_say(string text) => WatchdogSchedule.TryParse(text, out _).ShouldBeFalse();
}
#endif
