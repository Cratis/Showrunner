// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Generates and rotates the signing keys of a Performance. Rotation moves the public half of the key in use to the pinned previous keys, so tokens signed before still verify, and replaces the forwarded identity key and certificates. The forwarded identity material exists only while the hop from AuthProxy to the application is signed.
/// </summary>
public static class SigningKeys
{
    const int KeySizeInBits = 3072;

    /// <summary>
    /// Makes sure a Performance has signing keys, rotating them when the rotation counter was raised.
    /// </summary>
    /// <param name="existing">The state that is stored, or null when there is none.</param>
    /// <param name="rotation">The rotation counter in the spec.</param>
    /// <param name="retainPrevious">How many previous public keys stay pinned.</param>
    /// <param name="signedHop">The names the certificates of the signed hop from AuthProxy to the application are issued for, or null when the hop is not signed: no forwarded identity material is generated or kept then.</param>
    /// <param name="now">The current time, which decides when a certificate is renewed.</param>
    /// <returns>The state to store.</returns>
    public static SigningKeyState Ensure(SigningKeyState? existing, int rotation, int retainPrevious, BackendHosts? signedHop, DateTimeOffset now) =>
        Ensure(existing, rotation, retainPrevious, signedHop, null, now);

    /// <summary>
    /// Gets the keys a Performance needs, with what its own Cratis Identity and AuthProxy share when it runs one.
    /// </summary>
    /// <param name="existing">The state that is stored, or null when there is none.</param>
    /// <param name="rotation">The rotation the spec asks for.</param>
    /// <param name="retainPrevious">How many replaced keys stay trusted.</param>
    /// <param name="signedHop">The names of the signed hop to the application, or null when the hop is plain.</param>
    /// <param name="identity">The names the Performance's Cratis Identity answers to, or null when it runs none.</param>
    /// <param name="now">The time.</param>
    /// <returns>The state.</returns>
    public static SigningKeyState Ensure(SigningKeyState? existing, int rotation, int retainPrevious, BackendHosts? signedHop, IdentityHosts? identity, DateTimeOffset now)
    {
        var retain = Math.Max(0, retainPrevious);
        if (existing is null)
        {
            return new(new(Generate(), []), new(Generate(), []), rotation, ForwardedIdentity(null, rotation, rotate: false, retain, signedHop, now), Identity(null, rotation, rotate: false, retain, identity, now));
        }

        if (rotation <= existing.Rotation)
        {
            return existing with
            {
                Invitation = Trim(existing.Invitation, retain),
                Attestation = Trim(existing.Attestation, retain),
                ForwardedIdentity = ForwardedIdentity(existing.ForwardedIdentity, existing.Rotation, rotate: false, retain, signedHop, now),
                Identity = Identity(existing.Identity, existing.Rotation, rotate: false, retain, identity, now)
            };
        }

        return new(
            Rotate(existing.Invitation, retain),
            Rotate(existing.Attestation, retain),
            rotation,
            ForwardedIdentity(existing.ForwardedIdentity, rotation, rotate: true, retain, signedHop, now),
            Identity(existing.Identity, rotation, rotate: true, retain, identity, now));
    }

    /// <summary>
    /// Generates a new RSA key pair.
    /// </summary>
    /// <returns>The key pair.</returns>
    public static SigningKeyMaterial Generate()
    {
        using var rsa = RSA.Create(KeySizeInBits);
        var parameters = rsa.ExportParameters(false);
        var thumbprint = $$"""{"e":"{{Base64Url(parameters.Exponent!)}}","kty":"RSA","n":"{{Base64Url(parameters.Modulus!)}}"}""";
        var keyId = Base64Url(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(thumbprint)));
        return new(keyId, rsa.ExportPkcs8PrivateKeyPem(), rsa.ExportSubjectPublicKeyInfoPem());
    }

    static ForwardedIdentityMaterial? ForwardedIdentity(ForwardedIdentityMaterial? existing, int rotation, bool rotate, int retain, BackendHosts? signedHop, DateTimeOffset now) =>
        signedHop is null ? null : ForwardedIdentityKeys.Ensure(existing, rotation, rotate, retain, signedHop, now);

    static IdentityMaterial? Identity(IdentityMaterial? existing, int rotation, bool rotate, int retain, IdentityHosts? hosts, DateTimeOffset now) =>
        hosts is null ? null : IdentityKeys.Ensure(existing, rotation, rotate, retain, hosts.Names, hosts.Authority, now);

    static KeyRing Rotate(KeyRing ring, int retain) =>
        Trim(new(Generate(), [new(ring.Current.KeyId, ring.Current.PublicKeyPem), .. ring.Previous]), retain);

    static KeyRing Trim(KeyRing ring, int retain) =>
        ring.Previous.Count <= retain ? ring : ring with { Previous = [.. ring.Previous.Take(retain)] };

    static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
