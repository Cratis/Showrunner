// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformanceReconciler;

public class when_the_proxy_no_longer_keeps_a_browser_on_one_replica : a_reconciliation
{
    void Establish() => _cluster.DeploymentsReady = true;

    Task Because() => Reconcile();

    [Fact] void should_apply_no_service_of_the_replicas() => _cluster.AppliedOf<V1Service>().Any(service => service.Metadata.Name == "crm-app-replicas").ShouldBeFalse();
    [Fact] void should_delete_the_one_that_was_left() => _cluster.Deleted.ShouldContain("V1Service/crm-app-replicas");
}
#endif
