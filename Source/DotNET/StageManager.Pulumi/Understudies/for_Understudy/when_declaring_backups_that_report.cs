// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorUnderstudySpec = Cratis.Showrunner.StageManager.Understudies.UnderstudySpec;

namespace Cratis.Showrunner.StageManager.Pulumi.Understudies.for_Understudy;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_backups_that_report : Specification
{
    OperatorUnderstudySpec _spec;

    async Task Because()
    {
        var declared = await DeclaredResources.Run(() => _ = new Understudy(
            "stage-manager-understudy",
            new UnderstudyArgs
            {
                Name = "keldakraft",
                Namespace = PulumiSpecs.Namespace,
                ProductionName = "keldakraft",
                Storage = new UnderstudyStorageArgs
                {
                    Endpoint = "https://objects.example.com",
                    Region = "europe-1",
                    Bucket = "keldakraft-backups",
                    PathStyle = true,
                    AccessKey = "data-access-key",
                    SecretKey = "data-secret-key",
                },
                Reporting = new UnderstudyReportingArgs { EventStore = "KeldaKraft" },
            }));
        _spec = declared.SpecOf<OperatorUnderstudySpec>("Understudy");
    }

    [Fact] void should_report_to_the_outbox_of_the_event_store() => _spec.Reporting!.EventStore.ShouldEqual("KeldaKraft");
    [Fact] void should_report_to_the_default_namespace() => _spec.Reporting!.Namespace.ShouldEqual("Default");
}
#endif
