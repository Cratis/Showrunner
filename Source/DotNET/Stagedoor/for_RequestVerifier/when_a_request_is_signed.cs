// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.given;
using Cratis.Showrunner.Stagedoor.Signing;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.for_RequestVerifier;

public class when_a_request_is_signed : an_authority
{
    static readonly byte[] _body = [1, 2, 3];
    Admission _fine;
    Admission _again;
    Admission _otherBody;
    Admission _otherPath;
    Admission _old;
    Admission _forged;

    async Task Because()
    {
        var code = await _authority.CreateEnrollment(_environment, StagedoorRole.StageManager, "operator");
        var issued = (await _authority.Redeem(code.EnrollmentId, code.Secret, NewKey(out var key))).Identity!;
        using var certificate = X509CertificateLoader.LoadCertificate(issued.Certificate).CopyWithPrivateKey(key);
        var requests = new RequestVerifier(_verifier, _time);

        var request = SignedRequest.Sign(certificate, "POST", "/stagedoor/facts", _body, _time.GetUtcNow());
        _fine = await requests.Verify(request, "POST", "/stagedoor/facts", _body);
        _again = await requests.Verify(request, "POST", "/stagedoor/facts", _body);
        var second = SignedRequest.Sign(certificate, "POST", "/stagedoor/facts", _body, _time.GetUtcNow());
        _otherBody = await requests.Verify(second, "POST", "/stagedoor/facts", [9]);
        var third = SignedRequest.Sign(certificate, "POST", "/stagedoor/facts", _body, _time.GetUtcNow());
        _otherPath = await requests.Verify(third, "POST", "/stagedoor/other", _body);
        var stale = SignedRequest.Sign(certificate, "POST", "/x", _body, _time.GetUtcNow().AddMinutes(-10));
        _old = await requests.Verify(stale, "POST", "/x", _body);

        // The certificate is the authority's, but the sender does not hold its key.
        using var thief = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = X509CertificateLoader.LoadCertificate(issued.Certificate);
        var forged = SignedRequest.Sign(new CertificateRequest("CN=x", thief, HashAlgorithmName.SHA256).CreateSelfSigned(_time.GetUtcNow().AddDays(-1), _time.GetUtcNow().AddDays(1)), "POST", "/x", _body, _time.GetUtcNow());
        _forged = await requests.Verify(forged with { Certificate = Convert.ToBase64String(other.RawData) }, "POST", "/x", _body);
    }

    [Fact] void should_admit_it() => _fine.Admitted.ShouldBeTrue();
    [Fact] void should_name_the_environment() => _fine.Identity!.Value.Environment.ShouldEqual(_environment);
    [Fact] void should_refuse_a_replay() => _again.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_a_changed_body() => _otherBody.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_a_changed_path() => _otherPath.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_an_old_request() => _old.Admitted.ShouldBeFalse();
    [Fact] void should_refuse_a_signature_by_another_key() => _forged.Admitted.ShouldBeFalse();
}
#endif
