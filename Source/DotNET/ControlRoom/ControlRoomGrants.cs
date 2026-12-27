// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Signs and checks <see cref="ControlRoomGrant"/>s. The control plane signs with the key of its tunnel certificate; an environment checks with the
/// certificate it validated against the control plane's authority when it opened the tunnel, so nothing else has to be configured.
/// </summary>
/// <remarks>
/// Checking a grant keeps no state: the same grant passes again until it expires. Whoever runs the request must also refuse a request id it has
/// already run, as Stage Manager does, so that a grant runs its request only once.
/// </remarks>
public static class ControlRoomGrants
{
    /// <summary>
    /// The longest a grant may still have to live when it is verified. A grant is made for a request that is sent at once, so one that is good for
    /// longer was not made by this protocol, and remembering it to refuse a repeat would have no end.
    /// </summary>
    public static readonly TimeSpan MaximumLifetime = TimeSpan.FromMinutes(10);

    const int MaximumTokenLength = 8 * 1024;

    /// <summary>
    /// Signs a grant.
    /// </summary>
    /// <param name="grant">The <see cref="ControlRoomGrant"/>.</param>
    /// <param name="certificate">The certificate of the control plane, with its private key.</param>
    /// <returns>The signed grant, as text for <see cref="TunnelFrame.Grant"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the certificate has no private key.</exception>
    public static string Sign(ControlRoomGrant grant, X509Certificate2 certificate)
    {
        return SignPayload(JsonSerializer.SerializeToUtf8Bytes(grant, ControlRoomJson.Options), certificate);
    }

    static string SignPayload(byte[] payload, X509Certificate2 certificate)
    {
        byte[] signature;
        using (var ecdsa = certificate.GetECDsaPrivateKey())
        {
            if (ecdsa is not null)
            {
                signature = ecdsa.SignData(payload, HashAlgorithmName.SHA256);
                return Format(payload, signature);
            }
        }

        using var rsa = certificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The certificate has no private key to sign grants with.");
        signature = rsa.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        return Format(payload, signature);
    }

    /// <summary>
    /// Checks a signed grant.
    /// </summary>
    /// <param name="token">The text of <see cref="TunnelFrame.Grant"/>.</param>
    /// <param name="certificate">The certificate of the control plane.</param>
    /// <param name="requestId">The id of the request that carries the grant.</param>
    /// <param name="operation">The operation of the request.</param>
    /// <param name="target">The target of the request, or empty.</param>
    /// <param name="now">The time to check the expiry against.</param>
    /// <returns>The <see cref="ControlRoomGrant"/>, or null when it is not good for exactly this request.</returns>
    public static ControlRoomGrant? Verify(string token, X509Certificate2 certificate, string requestId, string operation, string target, DateTimeOffset now) =>
        Verify(token, certificate, requestId, operation, target, now, null, null);

    /// <summary>
    /// Verifies a grant for exactly one request to exactly one environment. A grant that names an audience or the digest of a payload must name this
    /// environment and this payload; one that names neither comes from a control plane that does not say, and is held to the rest.
    /// </summary>
    /// <param name="token">The grant, as it arrived.</param>
    /// <param name="certificate">The certificate the control plane presented on the tunnel.</param>
    /// <param name="requestId">The id of the request.</param>
    /// <param name="operation">The operation asked for.</param>
    /// <param name="target">What the operation acts on.</param>
    /// <param name="now">The time.</param>
    /// <param name="audience">The identity of this environment, or null to leave it unchecked.</param>
    /// <param name="requestPayload">The payload of the request, or null to leave it unchecked.</param>
    /// <returns>The grant, or null when it does not allow the request.</returns>
    public static ControlRoomGrant? Verify(string token, X509Certificate2 certificate, string requestId, string operation, string target, DateTimeOffset now, string? audience, byte[]? requestPayload)
    {
        if (string.IsNullOrEmpty(token) || token.Length > MaximumTokenLength)
        {
            return null;
        }

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        byte[] payload;
        byte[] signature;
        try
        {
            payload = FromBase64Url(parts[0]);
            signature = FromBase64Url(parts[1]);
        }
        catch (FormatException)
        {
            return null;
        }

        if (!SignatureIsValid(payload, signature, certificate))
        {
            return null;
        }

        var grant = ControlRoomJson.Read<ControlRoomGrant>(payload);
        if (grant is null
            || grant.ExpiresAt <= now
            || !string.Equals(grant.RequestId, requestId, StringComparison.Ordinal)
            || !string.Equals(grant.Operation, operation, StringComparison.Ordinal)
            || !string.Equals(grant.Target, target, StringComparison.Ordinal)
            || grant.ExpiresAt - now > MaximumLifetime
            || (audience is not null && !string.IsNullOrEmpty(grant.Audience) && !string.Equals(grant.Audience, audience, StringComparison.Ordinal))
            || (requestPayload is not null && !string.IsNullOrEmpty(grant.PayloadDigest) && !string.Equals(grant.PayloadDigest, Digest(requestPayload), StringComparison.Ordinal)))
        {
            return null;
        }

        return grant;
    }

    /// <summary>
    /// Signs a grant that lasts as long as its holder. It is signed once, stored by the environment, and each request then carries a proof (<see cref="ControlRoomGrant"/>) that names it.
    /// </summary>
    /// <param name="definition">The <see cref="ControlRoomGrantDefinition"/>.</param>
    /// <param name="certificate">The certificate of the control plane, with its private key.</param>
    /// <returns>The signed grant, as text.</returns>
    public static string SignDefinition(ControlRoomGrantDefinition definition, X509Certificate2 certificate) =>
        SignPayload(JsonSerializer.SerializeToUtf8Bytes(definition, ControlRoomJson.Options), certificate);

    /// <summary>
    /// Checks a signed grant that lasts as long as its holder. It checks the signature, and that the grant is for this environment; whether it has ended is the environment's to say, since it is the one that knows when the holder ended.
    /// </summary>
    /// <param name="token">The signed grant.</param>
    /// <param name="certificate">The certificate the control plane presented on the tunnel.</param>
    /// <param name="audience">The identity of this environment, or null to leave it unchecked.</param>
    /// <returns>The grant, or null when it is not signed by the control plane, or is for another environment.</returns>
    public static ControlRoomGrantDefinition? VerifyDefinition(string token, X509Certificate2 certificate, string? audience)
    {
        if (string.IsNullOrEmpty(token) || token.Length > MaximumTokenLength * 4)
        {
            return null;
        }

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        byte[] payload;
        byte[] signature;
        try
        {
            payload = FromBase64Url(parts[0]);
            signature = FromBase64Url(parts[1]);
        }
        catch (FormatException)
        {
            return null;
        }

        if (!SignatureIsValid(payload, signature, certificate))
        {
            return null;
        }

        var definition = ControlRoomJson.Read<ControlRoomGrantDefinition>(payload);
        return definition is null || (audience is not null && !string.IsNullOrEmpty(definition.Audience) && !string.Equals(definition.Audience, audience, StringComparison.Ordinal))
            ? null
            : definition;
    }

    /// <summary>
    /// Gets the digest of a payload as a grant carries it.
    /// </summary>
    /// <param name="payload">The payload of the request.</param>
    /// <returns>The SHA-256 in lowercase hex.</returns>
    public static string Digest(ReadOnlySpan<byte> payload) => Convert.ToHexStringLower(SHA256.HashData(payload));

    static bool SignatureIsValid(byte[] payload, byte[] signature, X509Certificate2 certificate)
    {
        using var ecdsa = certificate.GetECDsaPublicKey();
        if (ecdsa is not null)
        {
            return ecdsa.VerifyData(payload, signature, HashAlgorithmName.SHA256);
        }

        using var rsa = certificate.GetRSAPublicKey();
        return rsa?.VerifyData(payload, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss) == true;
    }

    static string Format(byte[] payload, byte[] signature) => ToBase64Url(payload) + "." + ToBase64Url(signature);

    static string ToBase64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    static byte[] FromBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
        return Convert.FromBase64String(padded);
    }
}
