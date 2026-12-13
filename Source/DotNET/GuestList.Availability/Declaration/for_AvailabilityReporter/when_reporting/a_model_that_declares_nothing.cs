// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Manifest = Cratis.Arc.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// A product whose model declares nothing reports nothing. Once it has reported, a start whose model declares nothing,
/// which is also how a model reads before it is loaded, takes nothing back.
/// </summary>
public class a_model_that_declares_nothing : a_product_reporting
{
    AvailabilityReport _beforeReporting;
    AvailabilityReport _afterReporting;

    async Task Because()
    {
        _beforeReporting = await ReporterFor(Manifest.AvailabilityManifest.Empty).Report(_eventStore);
        await ReporterFor(PlusAndPreview).Report(_eventStore);
        _afterReporting = await ReporterFor(Manifest.AvailabilityManifest.Empty).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_say_there_was_nothing_to_report() => _beforeReporting.ShouldEqual(AvailabilityReport.NothingDeclared);
    [Fact] void should_take_nothing_back() => _afterReporting.ShouldEqual(AvailabilityReport.Unchanged);
    [Fact] void should_have_reported_only_what_the_model_declared() => _reported.Count.ShouldEqual(3);
}
#endif
