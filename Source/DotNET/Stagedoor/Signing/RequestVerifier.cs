// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.Signing;

/// <summary>
/// Admits a signed request: the certificate is the authority's and not revoked, the signature is the certificate's key's over exactly this request, the request is recent and has not been seen before.
/// </summary>
/// <param name="verifier">The verifier of certificates.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class RequestVerifier(StagedoorVerifier verifier, TimeProvider timeProvider)
{
    static readonly TimeSpan _window = TimeSpan.FromMinutes(5);
    readonly Dictionary<string, DateTimeOffset> _seen = [];
    readonly Lock _lock = new();

    /// <summary>
    /// Verifies a request.
    /// </summary>
    /// <param name="request">The headers it carried.</param>
    /// <param name="method">The method.</param>
    /// <param name="pathAndQuery">The path and query.</param>
    /// <param name="body">The body.</param>
    /// <returns>The admission, naming who sent it.</returns>
    public async Task<Admission> Verify(SignedRequest request, string method, string pathAndQuery, byte[] body)
    {
        var now = timeProvider.GetUtcNow();
        if ((now - DateTimeOffset.FromUnixTimeSeconds(request.Timestamp)).Duration() > _window)
        {
            return Admission.Refused("request not recent");
        }

        X509Certificate2 certificate;
        byte[] signature;
        try
        {
            certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(request.Certificate));
            signature = Convert.FromBase64String(request.Signature);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            return Admission.Refused("malformed");
        }

        using (certificate)
        {
            var admission = await verifier.Verify(certificate);
            if (!admission.Admitted)
            {
                return admission;
            }

            using var key = certificate.GetECDsaPublicKey();
            if (key?.VerifyData(SignedRequest.Canonical(method, pathAndQuery, request.Timestamp, request.Nonce, body), signature, HashAlgorithmName.SHA256) != true)
            {
                return Admission.Refused("bad signature");
            }

            return Remember(request, now) ? admission : Admission.Refused("replayed");
        }
    }

    /// <summary>
    /// Remembers a nonce, forgetting those that are too old to be replayed.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="now">The time.</param>
    /// <returns>False when it was seen before.</returns>
    bool Remember(SignedRequest request, DateTimeOffset now)
    {
        lock (_lock)
        {
            foreach (var old in _seen.Where(pair => now - pair.Value > _window * 2).Select(pair => pair.Key).ToList())
            {
                _seen.Remove(old);
            }

            return _seen.TryAdd(request.Certificate.GetHashCode(StringComparison.Ordinal) + request.Nonce, now);
        }
    }
}
