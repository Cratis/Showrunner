// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// The product starts twice with the same model: the first start reports one fact for each thing it declares, read back
/// from its own outbox, and the second reports nothing.
/// </summary>
public class the_same_declarations_on_two_starts : a_product_reporting
{
    AvailabilityReport _first;
    AvailabilityReport _second;

    async Task Because()
    {
        _first = await ReporterFor(PlusAndPreview).Report(_eventStore);
        _second = await ReporterFor(PlusAndPreview).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_the_first_start() => _first.ShouldEqual(AvailabilityReport.Reported);
    [Fact] void should_not_report_the_second_start() => _second.ShouldEqual(AvailabilityReport.Unchanged);
    [Fact] void should_report_one_fact_for_each_thing_declared() => Facts.Select(fact => fact.GetType()).ShouldEqual([typeof(AudienceDeclared), typeof(AudienceDeclared), typeof(GateDeclared)]);
    [Fact] void should_report_the_audiences_in_order() => Facts.OfType<AudienceDeclared>().Select(audience => audience.Name.Value).ShouldEqual(["Plus", "Preview"]);
    [Fact] void should_report_what_the_audiences_are_for() => Facts.OfType<AudienceDeclared>().First().Description.ShouldEqual("Plus customers");
    [Fact] void should_report_for_the_product() => Facts.OfType<AudienceDeclared>().First().Product.Value.ShouldEqual("ledger");
    [Fact] void should_report_the_environment() => Facts.OfType<AudienceDeclared>().First().Environment.Value.ShouldEqual("Staging");
    [Fact] void should_report_what_opens_the_gate() => Facts.OfType<GateDeclared>().Single().Alternatives.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Plus"]);
    [Fact] void should_report_under_the_product() => _reported.Select(@event => @event.Context.EventSourceId.Value).Distinct().ShouldEqual(["ledger"]);
}
#endif
