// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.Operations.Cluster.for_Quantity;

public class when_reading_a_cpu_quantity : Specification
{
    [Fact] void should_read_millicores() => Quantity.CpuMillis("250m").ShouldEqual(250);
    [Fact] void should_read_whole_cores() => Quantity.CpuMillis("2").ShouldEqual(2000);
    [Fact] void should_read_fractions_of_a_core() => Quantity.CpuMillis("0.5").ShouldEqual(500);
    [Fact] void should_read_nothing_as_zero() => Quantity.CpuMillis(null).ShouldEqual(0);
    [Fact] void should_read_what_it_cannot_as_zero() => Quantity.CpuMillis("lots").ShouldEqual(0);
}
#endif
