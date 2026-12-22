// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom.given;

/// <summary>
/// An authority that answers the way Chronicle's does. Chronicle publishes no conformance vectors for enrollment, so the answers here are written out
/// from the released contract: FederationIssuance and FederationIssuanceOutcome in Chronicle v19.263.1 (95104fc4).
/// </summary>
public class an_enrollment_authority : Specification
{
    protected const string Endpoint = "https://enrollment.invalid";
    protected const string Identity = "spiffe://chronicle/customer/x/kernel/env-1";

    protected ControlRoomEnrollmentClient _client;
    protected ControlRoomEnrollmentCode _code;
    protected X509Certificate2 _authority;
    protected an_expiring_clock _clock;

    /// <summary>The public key of every certificate request that arrived, in order.</summary>
    protected List<string> _requestedKeys = [];

    /// <summary>Decides how the next issuance is answered. The default is a complete answer.</summary>
    protected Func<byte[], HttpResponseMessage> _answer = Complete;

    protected static HttpResponseMessage Complete(byte[] body) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };

    protected static HttpResponseMessage Refusal(HttpStatusCode status, string outcome) => new(status)
    {
        Content = new StringContent(
            $$"""{"outcome":{{outcome}},"certificate":"","authority":"","identity":"","serial":"","notAfter":"0001-01-01T00:00:00+00:00","endpoint":""}""",
            Encoding.UTF8,
            "application/json")
    };

    /// <summary>
    /// Redeems a code of its own twice, both answered the same way, and tells whether both requests had the same key.
    /// </summary>
    /// <param name="enrollmentId">The id of the enrollment, which no other attempt uses.</param>
    /// <param name="answer">Makes the answer.</param>
    /// <returns>The credentials of the first attempt, and whether the second one used its key.</returns>
    protected async Task<(ControlRoomCredentials? First, bool SameKey)> RedeemTwice(string enrollmentId, Func<HttpResponseMessage> answer)
    {
        var code = _code with { EnrollmentId = enrollmentId };
        var before = _requestedKeys.Count;
        _answer = _ => answer();
        var first = await _client.Redeem(code, CancellationToken.None);
        await _client.Redeem(code, CancellationToken.None);
        return (first, _requestedKeys[before] == _requestedKeys[before + 1]);
    }

    void Establish()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=authority", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        _authority = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        _code = new(Endpoint, ControlRoomChain.Fingerprint(_authority), "enrollment-1", "fixture");
        _clock = new();
        _client = new(_clock, (_, _) => new authority_handler(this));
    }

    void Destroy() => _authority.Dispose();

    byte[] Issue(string certificateRequest)
    {
        var request = CertificateRequest.LoadSigningRequest(Convert.FromBase64String(certificateRequest), HashAlgorithmName.SHA256);
        _requestedKeys.Add(Convert.ToBase64String(request.PublicKey.ExportSubjectPublicKeyInfo()));

        var names = new SubjectAlternativeNameBuilder();
        names.AddUri(new(Identity));
        request.CertificateExtensions.Add(names.Build());
        var notAfter = DateTimeOffset.UtcNow.AddDays(7);
        using var issued = request.Create(_authority, DateTimeOffset.UtcNow.AddHours(-1), notAfter, RandomNumberGenerator.GetBytes(16));
        return Encoding.UTF8.GetBytes(
            $$"""{"outcome":"Issued","certificate":"{{Convert.ToBase64String(issued.RawData)}}","authority":"{{Convert.ToBase64String(_authority.RawData)}}","identity":"{{Identity}}","serial":"{{issued.SerialNumber}}","notAfter":"{{notAfter:O}}","endpoint":"{{Endpoint}}"}""");
    }

    sealed class authority_handler(an_enrollment_authority authority) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Get)
            {
                return Complete(authority._authority.RawData);
            }

            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            return authority._answer(authority.Issue(body.RootElement.GetProperty("csr").GetString()!));
        }
    }
}
#endif
