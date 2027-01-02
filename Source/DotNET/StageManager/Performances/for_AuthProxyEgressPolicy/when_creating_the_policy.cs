// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AuthProxyEgressPolicy;

public class when_creating_the_policy : Specification
{
    V1NetworkPolicy _policy;
    V1NetworkPolicy _withoutProviders;
    V1NetworkPolicy _withoutAuthProxy;

    void Because()
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.AuthProxy.Enabled = true;
        _policy = AuthProxyEgressPolicy.Create(performance)!;
        performance.Spec.AuthProxy.Providers = [];
        _withoutProviders = AuthProxyEgressPolicy.Create(performance);
        performance.Spec.AuthProxy.Providers = [new()];
        performance.Spec.AuthProxy.Enabled = false;
        _withoutAuthProxy = AuthProxyEgressPolicy.Create(performance);
    }

    [Fact] void should_create_none_without_providers() => _withoutProviders.ShouldBeNull();
    [Fact] void should_create_none_without_authproxy() => _withoutAuthProxy.ShouldBeNull();
    [Fact] void should_select_authproxy() => _policy.Spec.PodSelector.MatchLabels["app.kubernetes.io/name"].ShouldEqual("authproxy");
    [Fact] void should_limit_egress_only() => _policy.Spec.PolicyTypes.ShouldContainOnly(["Egress"]);
    [Fact] void should_keep_dns_open() => _policy.Spec.Egress[0].Ports.All(port => port.Port.Value == "53").ShouldBeTrue();
    [Fact] void should_open_the_public_internet_on_https_without_the_private_ranges() => _policy.Spec.Egress[2].To.Single().IpBlock.Except.ShouldContainOnly(ApplicationEgressPolicy.PrivateRanges);
    [Fact] void should_open_only_https() => _policy.Spec.Egress[2].Ports.Select(port => port.Port.Value).ShouldContainOnly(["443"]);
}
#endif
