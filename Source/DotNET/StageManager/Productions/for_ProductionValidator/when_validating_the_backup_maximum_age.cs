// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionValidator;

public class when_validating_the_backup_maximum_age : Specification
{
    static IReadOnlyList<string> Validate(int? days)
    {
        var spec = ProductionSamples.External();
        spec.BackupMaxAgeDays = days;
        return ProductionValidator.Validate(spec);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    void should_refuse_a_cap_below_one_day(int days) =>
        Validate(days).ShouldContain(problem => problem.StartsWith("backupMaxAgeDays must be at least 1", StringComparison.Ordinal));

    [Fact] void should_accept_no_cap() => Validate(null).ShouldBeEmpty();
}
#endif
