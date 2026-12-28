// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Integration.given;

namespace Cratis.Showrunner.StageManager.Integration.for_ChronicleEncryptionCertificate;

public class when_tls_renews_with_the_legacy_configuration : Specification
{
    (bool Delivered, bool MissingCertificate, bool TokenIssued, bool RetiredKeys) _outcome;

    async Task Because() => _outcome = await ChronicleEncryptionRestart.Run(upgrade: false);

    [Fact] void should_refuse_the_stored_webhook_credential_because_the_old_certificate_is_missing() =>
        (!_outcome.Delivered && _outcome.MissingCertificate).ShouldBeTrue();
}
#endif
