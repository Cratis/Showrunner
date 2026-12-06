// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.Stagedoor.given;

namespace Cratis.Showrunner.Stagedoor.for_StagedoorClient;

public class when_the_authority_presents_another_root : a_component
{
    EnrollmentOutcome _outcome;

    async Task Because()
    {
        var code = await _authority.CreateEnrollment(_environment, StagedoorRole.Kernel, "operator");
        using var impostor = new CertificateRequest("CN=impostor", ECDsa.Create(), HashAlgorithmName.SHA256).CreateSelfSigned(_time.GetUtcNow().AddDays(-1), _time.GetUtcNow().AddDays(1));
        _transport.RootOverride = impostor.RawData;
        _outcome = await _client.Enroll(code.Format());
    }

    [Fact] void should_refuse_to_enroll() => _outcome.ShouldEqual(EnrollmentOutcome.WrongRoot);
    [Fact] void should_not_send_the_secret() => _transport.Redemptions.ShouldEqual(0);
    [Fact] void should_keep_no_identity() => _identities.Load().Result.ShouldBeNull();
}
#endif
