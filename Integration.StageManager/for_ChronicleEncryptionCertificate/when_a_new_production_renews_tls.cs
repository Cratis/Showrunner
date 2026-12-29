// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Integration.given;

namespace Cratis.Showrunner.StageManager.Integration.for_ChronicleEncryptionCertificate;

public class when_a_new_production_renews_tls : Specification
{
    (bool Delivered, bool MissingCertificate, bool TokenIssued, bool RetiredKeys) _outcome;

    async Task Because() => _outcome = await ChronicleEncryptionRestart.Run(upgrade: false, newProduction: true);

    [Fact] void should_deliver_the_webhook_using_its_stored_oauth_secret() => _outcome.Delivered.ShouldBeTrue();
    [Fact] void should_issue_a_new_client_token() => _outcome.TokenIssued.ShouldBeTrue();
    [Fact] void should_keep_the_certificates_used_by_stored_data_protection_keys() => (_outcome.TokenIssued && !_outcome.RetiredKeys).ShouldBeTrue();
}
#endif
