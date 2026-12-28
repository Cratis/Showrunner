// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionRestoreSecrets;

public class when_chronicle_has_a_dedicated_encryption_certificate : Specification
{
    Production _production;
    IReadOnlyList<string> _secrets;

    void Establish()
    {
        _production = ProductionSamples.Production(ProductionSamples.External());
        _production.Spec.Version = "16.34.0";
    }

    void Because() => _secrets = ProductionRestoreSecrets.For(_production);

    [Fact] void should_need_four() => _secrets.ShouldContainOnly("ledger-chronicle-federation-key", "ledger-chronicle-credentials", "ledger-chronicle-operator", "ledger-chronicle-encryption");
}
#endif
