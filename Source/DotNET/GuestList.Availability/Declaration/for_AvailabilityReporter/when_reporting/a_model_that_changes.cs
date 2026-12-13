// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_AvailabilityReporter.when_reporting;

/// <summary>
/// A later build no longer declares Preview, declares Gold and opens the gate for Gold: only those three changes are
/// reported, against what the first start reported.
/// </summary>
public class a_model_that_changes : a_product_reporting
{
    AvailabilityReport _second;
    IReadOnlyList<object> _changes;

    async Task Because()
    {
        await ReporterFor(PlusAndPreview).Report(_eventStore);
        _second = await ReporterFor(Declares(["Plus", "Gold"], "Billing", ["Gold"])).Report(_eventStore);
        await ReadReported();
        _changes = [.. Facts.Skip(3)];
    }

    [Fact] void should_report_the_change() => _second.ShouldEqual(AvailabilityReport.Reported);
    [Fact] void should_report_only_what_changed() => _changes.Select(fact => fact.GetType()).ShouldEqual([typeof(AudienceNoLongerDeclared), typeof(AudienceDeclared), typeof(GateChanged)]);
    [Fact] void should_say_preview_is_no_longer_declared() => ((AudienceNoLongerDeclared)_changes[0]).Name.Value.ShouldEqual("Preview");
    [Fact] void should_declare_gold() => ((AudienceDeclared)_changes[1]).Name.Value.ShouldEqual("Gold");
    [Fact] void should_say_what_opens_the_gate_now() => ((GateChanged)_changes[2]).Alternatives.Single().Audiences.Select(audience => audience.Value).ShouldEqual(["Gold"]);
}
#endif
