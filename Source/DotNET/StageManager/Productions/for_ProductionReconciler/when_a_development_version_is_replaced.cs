// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_a_development_version_is_replaced : a_production_reconciliation
{
    protected override ProductionSpec CreateSpec()
    {
        var spec = ProductionSamples.External();
        spec.Version = "19.148.0-development";
        return spec;
    }

    async Task Because()
    {
        await Reconcile();
        _production.Spec.Version = "19.150.0";
        await Reconcile();
    }

    [Fact] void should_clear_the_warning() => _production.Status.Conditions.ShouldNotContain(condition => condition.Type == "ChronicleVersionForProduction");
    [Fact] void should_record_the_newly_applied_version() => JsonSerializer.SerializeToElement(_production.Status).GetProperty("Version").GetString().ShouldEqual("19.150.0");
}
#endif
