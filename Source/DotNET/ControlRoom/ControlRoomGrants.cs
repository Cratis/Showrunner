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
    /// Signs a grant.
    /// </summary>
    /// <param name="grant">The <see cref="ControlRoomGrant"/>.</param>
    /// <param name="certificate">The certificate of the control plane, with its private key.</param>
    /// <returns>The signed grant, as text for <see cref="TunnelFrame.Grant"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the certificate has no private key.</exception>
    public static string Sign(ControlRoomGrant grant, X509Certificate2 certificate)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(grant, ControlRoomJson.Options);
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
    public static ControlRoomGrant? Verify(string token, X509Certificate2 certificate, string requestId, string operation, string target, DateTimeOffset now)
    {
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
            || !string.Equals(grant.Target, target, StringComparison.Ordinal))
        {
            return null;
        }

        return grant;
    }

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
