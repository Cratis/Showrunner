// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorPerformance = Cratis.Showrunner.StageManager.Performances.Performance;
using OperatorPerformanceSpec = Cratis.Showrunner.StageManager.Performances.PerformanceSpec;
using OperatorSpecValidator = Cratis.Showrunner.StageManager.Performances.SpecValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances.for_Performance;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_rehearsals : Specification
{
    DeclaredResources _declared;
    OperatorPerformanceSpec _spec;

    async Task Because()
    {
        _declared = await DeclaredResources.Run(() => _ = new Performance(
            "keldakraft",
            new PerformanceArgs
            {
                Namespace = PulumiSpecs.Namespace,
                ProductionName = "keldakraft",
                Application = new ApplicationArgs { Image = "ghcr.io/kelda/keldakraft:1.2.3", EventStores = ["KeldaKraft"] },
                Environment = new PerformanceEnvironmentArgs { Name = "production", ConfigMapName = "keldakraft-environment" },
                AuthProxy = new AuthProxyArgs { Providers = [new AuthProxyProviderArgs { Kind = AuthProxyProviderKind.GitHub, Identity = "GitHub" }] },
                Rehearsals = new RehearsalsArgs
                {
                    Selection = true,
                    Switching = true,
                    SelectionSource = new RehearsalSelectionSourceArgs
                    {
                        Url = "https://direct.example.com/environments/production/rehearsal-selection",
                        CredentialValue = "fake-rehearsal-source-credential-0123456789",
                    },
                },
            }));
        _spec = _declared.SpecOf<OperatorPerformanceSpec>("Performance");
    }

    [Fact] void should_open_the_operator_lock() => _spec.Rehearsals.Selection.ShouldBeTrue();
    [Fact] void should_allow_switching_in_the_application() => _spec.Rehearsals.Switching.ShouldBeTrue();
    [Fact] void should_poll_the_source() => _spec.Rehearsals.SelectionSource!.Url.ShouldEqual("https://direct.example.com/environments/production/rehearsal-selection");
    [Fact] void should_refer_to_the_credential_secret_it_writes() => _spec.Rehearsals.SelectionSource!.Credential.Name.ShouldEqual("keldakraft-rehearsal-selection");
    [Fact] void should_write_the_credential_to_the_secret() => _declared.StringData("keldakraft-rehearsal-selection", "credential").ShouldNotBeNull();
    [Fact] void should_be_valid_for_the_operator() => OperatorSpecValidator.Validate(new OperatorPerformance { Metadata = new() { Name = "keldakraft", NamespaceProperty = PulumiSpecs.Namespace }, Spec = _spec }).ShouldBeEmpty();
}
#endif
