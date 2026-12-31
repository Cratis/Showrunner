// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_the_secret_of_a_setting_is_missing : a_preparation
{
    protected override Performance CreatePerformance() => given.PerformanceSamples.Performance(onboarding: false, authentication: false);

    void Establish()
    {
        _performance.Spec.Environment = new();
        _performance.Spec.Ingress.Enabled = false;
        _performance.Spec.Application.Secrets = [new() { Name = "Cratis__MongoDB__Server", SecretRef = new() { Name = "mongo", Key = "uri" } }];
    }

    Task Because() => Prepare();

    [Fact] void should_not_prepare_the_performance() => _prepared.ShouldBeNull();
    [Fact] void should_be_blocked() => _status.Phase.ShouldEqual(PerformancePhase.Blocked);
    [Fact] void should_say_which_secret() => Condition("ApplicationSecretsResolved").Message.ShouldEqual("The Secret 'mongo' that holds the setting 'Cratis__MongoDB__Server' does not exist, or has no key 'uri'.");
    [Fact] void should_not_read_an_environment() => _resolver.Called.ShouldBeFalse();
}
#endif
