// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformanceReconciler;

public class when_the_performance_opens_rehearsals : a_reconciliation
{
    protected override Performance CreatePerformance()
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.Rehearsals.Selection = true;
        return performance;
    }

    Task Because() => Reconcile();

    [Fact] void should_apply_the_shared_secret_of_the_signed_hop() => _cluster.AppliedOf<V1Secret>().Count(secret => secret.Metadata.Name == "crm-forwarded-identity").ShouldEqual(1);
    [Fact] void should_report_the_forwarded_identity_key() => _performance.Status.SigningKeys.ForwardedIdentityKeyId.ShouldNotEqual(string.Empty);
    [Fact] void should_not_delete_the_shared_secret_of_the_signed_hop() => _cluster.Deleted.ShouldNotContain("V1Secret/crm-forwarded-identity");
}
#endif
