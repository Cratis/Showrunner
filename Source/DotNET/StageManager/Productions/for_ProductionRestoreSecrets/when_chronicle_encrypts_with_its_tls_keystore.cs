// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionRestoreSecrets;

public class when_chronicle_encrypts_with_its_tls_keystore : Specification
{
    Production _production;
    IReadOnlyList<string> _secrets;

    void Establish()
    {
        _production = ProductionSamples.Production(ProductionSamples.External());
        _production.Spec.Version = "16.33.0";
    }

    void Because() => _secrets = ProductionRestoreSecrets.For(_production);

    [Fact] void should_need_the_tls_secret_and_its_password_instead_of_the_encryption_secret() => _secrets.ShouldContainOnly("ledger-chronicle-federation-key", "ledger-chronicle-credentials", "ledger-chronicle-operator", "ledger-chronicle-tls", "ledger-chronicle-keystore");
}
#endif
