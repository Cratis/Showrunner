// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using Cratis.Showrunner.StageManager.Pulumi.given;
using OperatorProductionSpec = Cratis.Showrunner.StageManager.Productions.ProductionSpec;
using OperatorProductionValidator = Cratis.Showrunner.StageManager.Productions.ProductionValidator;

namespace Cratis.Showrunner.StageManager.Pulumi.Productions.for_Production;

[Collection(PulumiSpecs.Collection)]
public class when_declaring_a_production_that_caps_its_backups : Specification
{
    OperatorProductionSpec _spec;

    async Task Because()
    {
        var declared = await DeclaredResources.Run(() => _ = new Production(
            "production",
            new ProductionArgs
            {
                Namespace = PulumiSpecs.Namespace,
                Version = "19.164.2",
                BackupMaxAgeDays = 35,
                Database = new ProductionDatabaseArgs { Mode = DatabaseMode.Managed },
            }));
        _spec = declared.SpecOf<OperatorProductionSpec>("Production");
    }

    [Fact] void should_set_the_backup_maximum_age() => _spec.BackupMaxAgeDays.ShouldEqual(35);
    [Fact] void should_be_valid_for_the_operator() => OperatorProductionValidator.Validate(_spec).ShouldBeEmpty();
}
#endif
