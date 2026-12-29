// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyContract;

public class when_the_proxy_keeps_a_browser_on_one_replica : Specification
{
    IReadOnlyDictionary<string, string> _variables;
    IReadOnlyDictionary<string, string> _unpinned;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false);
        performance.Spec.AuthProxy.StickyRouting = true;
        _variables = AuthProxyContract.EnvironmentVariables(performance);
        _unpinned = AuthProxyContract.EnvironmentVariables(PerformanceSamples.Performance(onboarding: false));
    }

    [Fact] void should_turn_sticky_routing_on() => _variables["Cratis__AuthProxy__Services__application__Backend__StickyRouting__Enabled"].ShouldEqual("true");
    [Fact] void should_find_the_replicas_through_their_service() => _variables["Cratis__AuthProxy__Services__application__Backend__StickyRouting__ReplicaHost"].ShouldEqual("crm-app-replicas");
    [Fact] void should_keep_the_address_of_the_application() => _variables["Cratis__AuthProxy__Services__application__Backend__BaseUrl"].ShouldEqual(_unpinned["Cratis__AuthProxy__Services__application__Backend__BaseUrl"]);
    [Fact] void should_pin_nothing_by_default() => _unpinned.Keys.Any(key => key.Contains("StickyRouting", StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
