// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorPerformanceSpec = Cratis.Showrunner.StageManager.Performances.PerformanceSpec;
using OperatorSpecValidator = Cratis.Showrunner.StageManager.Performances.SpecValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances.for_Performance;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_an_application_with_settings_and_no_environment : Specification
{
    DeclaredResources _declared;
    OperatorPerformanceSpec _spec;

    async Task Because()
    {
        _declared = await DeclaredResources.Run(() => _ = new Performance(
            "diorama",
            new PerformanceArgs
            {
                Namespace = PulumiSpecs.Namespace,
                ChronicleConnectionSecret = new SecretReferenceArgs { Name = "diorama-chronicle", Key = "connectionString" },
                Application = new ApplicationArgs
                {
                    Image = "ghcr.io/cratis/diorama:1.0.0",
                    EventStores = ["Diorama"],
                    Settings = { ["Diorama__Orleans__Clustering"] = "MongoDB" },
                    Secrets = { ["Cratis__MongoDB__Server"] = new SecretReferenceArgs { Name = "diorama-mongodb", Key = "uri" } },
                    TrustedAuthorities = [new SecretReferenceArgs { Name = "diorama-chronicle-authority", Key = "ca.crt" }],
                },
            }));
        _spec = _declared.SpecOf<OperatorPerformanceSpec>("Performance");
    }

    [Fact] void should_give_the_plain_setting() => _spec.Application.Settings["Diorama__Orleans__Clustering"].ShouldEqual("MongoDB");
    [Fact] void should_name_the_secret_of_the_confidential_setting() => _spec.Application.Secrets.Single().SecretRef.Name.ShouldEqual("diorama-mongodb");
    [Fact] void should_name_its_key() => _spec.Application.Secrets.Single().SecretRef.Key.ShouldEqual("uri");
    [Fact] void should_name_the_variable() => _spec.Application.Secrets.Single().Name.ShouldEqual("Cratis__MongoDB__Server");
    [Fact] void should_trust_the_authority() => _spec.Application.TrustedAuthorities.Single().Key.ShouldEqual("ca.crt");
    [Fact] void should_name_no_environment() => _spec.Environment.ConfigMapRef.Name.ShouldBeEmpty();
    [Fact] void should_make_a_valid_spec() => OperatorSpecValidator.Validate(new() { Spec = _spec }).ShouldBeEmpty();
}
#endif
