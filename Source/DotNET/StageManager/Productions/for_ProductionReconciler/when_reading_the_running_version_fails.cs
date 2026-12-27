// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;
using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_reading_the_running_version_fails : a_production_reconciliation
{
    readonly HttpOperationException _error = new("StatefulSet lookup failed");
    Exception? _failure;

    void Establish()
    {
        _production.Spec.Version = "19.148.0-development";
        _cluster.StatefulSetReadError = _error;
    }

    async Task Because() => _failure = await Catch.Exception(Reconcile);

    [Fact] void should_propagate_the_read_error() => _failure.ShouldEqual(_error);
    [Fact] void should_apply_nothing() => _cluster.ApplyCalls.ShouldEqual(0);
    [Fact] void should_not_write_a_refusal() => _cluster.StatusWritten.ShouldBeNull();
}
#endif
