// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace Cratis.Showrunner.Stagedoor.Signing;

/// <summary>
/// What a signed request carries in its headers: the certificate that identifies the sender, when and once, and a signature over the request made with the certificate's key.
/// </summary>
/// <param name="Certificate">The sender's certificate, DER, base64.</param>
/// <param name="Timestamp">Unix seconds when it was signed.</param>
/// <param name="Nonce">A value used once.</param>
/// <param name="Signature">The signature, base64.</param>
public sealed record SignedRequest(string Certificate, long Timestamp, string Nonce, string Signature)
{
    /// <summary>The header carrying the certificate.</summary>
    public const string CertificateHeader = "X-Stagedoor-Certificate";

    /// <summary>The header carrying the time.</summary>
    public const string TimestampHeader = "X-Stagedoor-Timestamp";

    /// <summary>The header carrying the nonce.</summary>
    public const string NonceHeader = "X-Stagedoor-Nonce";

    /// <summary>The header carrying the signature.</summary>
    public const string SignatureHeader = "X-Stagedoor-Signature";

    /// <summary>
    /// Signs a request.
    /// </summary>
    /// <param name="identity">The sender's certificate, with its private key.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="pathAndQuery">The path and query.</param>
    /// <param name="body">The body, empty for none.</param>
    /// <param name="at">The time.</param>
    /// <returns>The headers to send.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the identity has no private key.</exception>
    public static SignedRequest Sign(X509Certificate2 identity, string method, string pathAndQuery, byte[] body, DateTimeOffset at)
    {
        using var key = identity.GetECDsaPrivateKey() ?? throw new InvalidOperationException("The identity carries no private key.");
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var timestamp = at.ToUnixTimeSeconds();
        var signature = key.SignData(Canonical(method, pathAndQuery, timestamp, nonce, body), HashAlgorithmName.SHA256);
        return new(Convert.ToBase64String(identity.RawData), timestamp, nonce, Convert.ToBase64String(signature));
    }

    /// <summary>
    /// Reads the headers of a request.
    /// </summary>
    /// <param name="header">Reads a header by name, null when absent.</param>
    /// <param name="request">The request, when all four are present and well formed.</param>
    /// <returns>True when read.</returns>
    public static bool TryRead(Func<string, string?> header, out SignedRequest request)
    {
        request = default!;
        var certificate = header(CertificateHeader);
        var nonce = header(NonceHeader);
        var signature = header(SignatureHeader);
        if (string.IsNullOrEmpty(certificate) || string.IsNullOrEmpty(nonce) || string.IsNullOrEmpty(signature) || !long.TryParse(header(TimestampHeader), out var timestamp))
        {
            return false;
        }

        request = new(certificate, timestamp, nonce, signature);
        return true;
    }

    /// <summary>
    /// Gets the bytes that are signed.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <param name="pathAndQuery">The path and query.</param>
    /// <param name="timestamp">The time.</param>
    /// <param name="nonce">The nonce.</param>
    /// <param name="body">The body.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Canonical(string method, string pathAndQuery, long timestamp, string nonce, byte[] body) =>
        Encoding.UTF8.GetBytes($"{method.ToUpperInvariant()}\n{pathAndQuery}\n{timestamp}\n{nonce}\n{Convert.ToHexString(SHA256.HashData(body))}");
}
