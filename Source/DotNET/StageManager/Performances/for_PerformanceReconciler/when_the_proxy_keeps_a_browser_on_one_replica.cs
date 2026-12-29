// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformanceReconciler;

public class when_the_proxy_keeps_a_browser_on_one_replica : a_reconciliation
{
    protected override Performance CreatePerformance()
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.AuthProxy.StickyRouting = true;
        return performance;
    }

    void Establish() => _cluster.DeploymentsReady = true;

    Task Because() => Reconcile();

    [Fact] void should_apply_the_service_of_the_replicas() => _cluster.AppliedOf<V1Service>().Any(service => service.Metadata.Name == "crm-app-replicas").ShouldBeTrue();
    [Fact] void should_not_delete_it() => _cluster.Deleted.ShouldNotContain("V1Service/crm-app-replicas");
}
#endif
