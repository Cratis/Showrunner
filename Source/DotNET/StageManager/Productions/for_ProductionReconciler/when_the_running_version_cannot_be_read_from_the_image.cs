// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_the_running_version_cannot_be_read_from_the_image : a_production_reconciliation
{
    Task Establish() => Reconcile();

    [Theory]
    [InlineData("registry.example:5000/cratis/chronicle")]
    [InlineData("cratis/chronicle@sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("example/other:19.148.0")]
    public async Task should_warn_and_still_reconcile(string image)
    {
        ChronicleContainer.Image = image;
        _production.Status = new();
        _production.Spec.Version = "19.150.0-development";

        await Reconcile();

        Condition(ProductionConditions.ChronicleVersionForProduction).Reason.ShouldEqual("DevelopmentVersion");
        ChronicleContainer.Image.ShouldEqual("cratis/chronicle:19.150.0-development");
    }
}
#endif
