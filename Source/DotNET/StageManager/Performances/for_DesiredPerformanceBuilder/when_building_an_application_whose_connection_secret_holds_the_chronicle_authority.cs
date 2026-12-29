// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_whose_connection_secret_holds_the_chronicle_authority : Specification
{
    V1Container _with;
    V1Container _without;
    V1Container _ante;
    V1Deployment _withDeployment;

    void Because()
    {
        _withDeployment = Application(DesiredPerformanceBuilder.Build(PerformanceSamples.Performance(onboarding: false, authentication: false), new("chronicle-connection", "connectionString", true), PerformanceSamples.Environment(), PerformanceSamples.Keys()));
        _with = _withDeployment.Spec.Template.Spec.Containers.Single();
        _without = Application(DesiredPerformanceBuilder.Build(PerformanceSamples.Performance(onboarding: false, authentication: false), new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys())).Spec.Template.Spec.Containers.Single();
        _ante = DesiredPerformanceBuilder.Build(PerformanceSamples.Performance(onboarding: true, authentication: false), new("chronicle-connection", "connectionString", true), PerformanceSamples.Environment(), PerformanceSamples.Keys())
            .Deployments.Single(deployment => deployment.Metadata.Name == "crm-ante").Spec.Template.Spec.Containers.Single();
    }

    static V1Deployment Application(DesiredPerformance desired) => desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-app");

    static string Variable(V1Container container, string name) => container.Env.SingleOrDefault(variable => variable.Name == name)?.Value;

    [Fact] void should_have_the_application_trust_that_authority() => Variable(_with, "Cratis__Chronicle__Tls__CaCertificatePath").ShouldEqual("/run/secrets/cratis/chronicle-ca.crt");
    [Fact] void should_have_the_application_validate_the_server() => Variable(_with, "Cratis__Chronicle__Tls__SkipCertificateValidation").ShouldEqual("false");
    [Fact] void should_mount_the_authority_beside_the_connection_string() =>
        _withDeployment.Spec.Template.Spec.Volumes.SelectMany(volume => volume.Projected?.Sources ?? [])
            .SelectMany(source => source.Secret?.Items ?? [])
            .Any(item => item.Key == "ca.crt" && item.Path == "chronicle-ca.crt").ShouldBeTrue();
    [Fact] void should_have_ante_validate_the_server_too() => Variable(_ante, "Cratis__Chronicle__Tls__SkipCertificateValidation").ShouldEqual("false");
    [Fact] void should_change_nothing_for_a_secret_without_the_authority() => Variable(_without, "Cratis__Chronicle__Tls__SkipCertificateValidation").ShouldBeNull();
}
#endif
