// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// The product reports from Staging, then the same model starts in Production: what Staging reported says nothing about
/// Production, so Production reports everything it declares.
/// </summary>
public class from_another_environment : a_product_reporting
{
    AvailabilityReport _production;

    async Task Because()
    {
        await ReporterFor(PlusAndPreview, "Staging").Report(_eventStore);
        _production = await ReporterFor(PlusAndPreview, "Production").Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_production() => _production.ShouldEqual(AvailabilityReport.Reported);
    [Fact] void should_report_everything_production_declares() => Facts.Skip(3).Select(fact => fact.GetType()).ShouldEqual([typeof(AudienceDeclared), typeof(AudienceDeclared), typeof(GateDeclared)]);
    [Fact] void should_report_it_for_production() => Facts.Skip(3).OfType<AudienceDeclared>().Select(audience => audience.Environment.Value).Distinct().ShouldEqual(["Production"]);
}
#endif
