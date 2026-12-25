// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorPerformance = Cratis.Showrunner.StageManager.Performances.Performance;
using OperatorPerformanceSpec = Cratis.Showrunner.StageManager.Performances.PerformanceSpec;
using OperatorSpecValidator = Cratis.Showrunner.StageManager.Performances.SpecValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances.for_Performance;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_cratis_identity : Specification
{
    const string Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10";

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
                Identity = new IdentityArgs { Product = Product },
            }));
        _spec = _declared.SpecOf<OperatorPerformanceSpec>("Performance");
    }

    [Fact] void should_turn_the_identity_on() => _spec.Identity.Enabled.ShouldBeTrue();
    [Fact] void should_name_the_product() => _spec.Identity.Product.ShouldEqual(Product);
    [Fact] void should_leave_the_image_to_the_operator() => _spec.Identity.Image.ShouldEqual(Cratis.Showrunner.StageManager.Performances.IdentitySpec.DefaultImage);
    [Fact] void should_be_valid_for_the_operator() => OperatorSpecValidator.Validate(new OperatorPerformance { Metadata = new() { Name = "keldakraft", NamespaceProperty = PulumiSpecs.Namespace }, Spec = _spec }).ShouldBeEmpty();
}
#endif
