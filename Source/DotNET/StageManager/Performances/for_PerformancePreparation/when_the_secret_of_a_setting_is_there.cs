// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_the_secret_of_a_setting_is_there : a_preparation
{
    protected override Performance CreatePerformance() => given.PerformanceSamples.Performance(onboarding: false, authentication: false);

    void Establish()
    {
        _performance.Spec.Environment = new();
        _performance.Spec.Ingress.Enabled = false;
        _performance.Spec.Application.Secrets = [new() { Name = "Cratis__MongoDB__Server", SecretRef = new() { Name = "mongo", Key = "uri" } }];
        _cluster.SecretValues["apps/mongo/uri"] = "the-value";
    }

    Task Because() => Prepare();

    [Fact] void should_prepare_the_performance() => _prepared.ShouldNotBeNull();
    [Fact] void should_not_read_an_environment() => _resolver.Called.ShouldBeFalse();
    [Fact] void should_keep_the_value_so_that_a_change_rolls_the_pods() => _prepared!.Environment.Values["~application-secret/mongo/uri"].ShouldEqual("the-value");
    [Fact] void should_not_make_it_a_file_of_the_application() => EnvironmentKeys.IsForApplication("~application-secret/mongo/uri").ShouldBeFalse();
}
#endif
