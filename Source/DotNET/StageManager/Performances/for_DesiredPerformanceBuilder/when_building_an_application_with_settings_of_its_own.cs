// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_with_settings_of_its_own : Specification
{
    V1Container _container;
    DesiredPerformance _desired;

    void Because()
    {
        var performance = PerformanceSamples.Performance(onboarding: false, authentication: false);
        performance.Spec.Environment = new();
        performance.Spec.Application.Settings = new Dictionary<string, string> { ["Diorama__Orleans__Clustering"] = "MongoDB" };
        performance.Spec.Application.Secrets = [new() { Name = "Cratis__MongoDB__Server", SecretRef = new() { Name = "mongo", Key = "uri" } }];
        performance.Spec.Application.TrustedAuthorities = [new() { Name = "chronicle-authority", Key = "ca.crt" }];

        _desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), new(string.Empty, new Dictionary<string, string>()), PerformanceSamples.Keys());
        _container = _desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-app").Spec.Template.Spec.Containers.Single();
    }

    string Variable(string name) => _container.Env.Single(variable => variable.Name == name).Value;

    [Fact] void should_give_the_application_its_plain_setting() => Variable("Diorama__Orleans__Clustering").ShouldEqual("MongoDB");
    [Fact] void should_fill_the_confidential_setting_from_the_secret() => _container.Env.Single(variable => variable.Name == "Cratis__MongoDB__Server").ValueFrom.SecretKeyRef.Name.ShouldEqual("mongo");
    [Fact] void should_fill_it_from_the_key() => _container.Env.Single(variable => variable.Name == "Cratis__MongoDB__Server").ValueFrom.SecretKeyRef.Key.ShouldEqual("uri");
    [Fact] void should_not_give_the_value_of_the_secret_as_text() => _container.Env.Single(variable => variable.Name == "Cratis__MongoDB__Server").Value.ShouldBeNull();
    [Fact] void should_trust_the_authority_beside_the_public_ones() => Variable("SSL_CERT_DIR").ShouldEqual("/etc/ssl/certs:/run/secrets/trusted-authorities");
    [Fact] void should_mount_the_authority() => _container.VolumeMounts.Any(mount => mount.MountPath == "/run/secrets/trusted-authorities").ShouldBeTrue();
    [Fact] void should_not_name_an_environment() => _container.Env.Any(variable => variable.Name == "CRATIS_ENVIRONMENT").ShouldBeFalse();
}
#endif
