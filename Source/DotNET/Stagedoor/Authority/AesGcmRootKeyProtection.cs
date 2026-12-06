// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// An <see cref="IRootKeyProtection"/> that wraps with AES-256-GCM under a 32 byte key-encryption key.
/// </summary>
public sealed class AesGcmRootKeyProtection : IRootKeyProtection
{
    const int NonceSize = 12;
    const int TagSize = 16;
    readonly byte[] _key;

    /// <summary>
    /// Initializes a new instance of the <see cref="AesGcmRootKeyProtection"/> class.
    /// </summary>
    /// <param name="keyEncryptionKey">The 32 byte key-encryption key.</param>
    public AesGcmRootKeyProtection(byte[] keyEncryptionKey)
    {
        ArgumentNullException.ThrowIfNull(keyEncryptionKey);
        if (keyEncryptionKey.Length != 32)
        {
            throw new ArgumentException("The key-encryption key must be 32 bytes.", nameof(keyEncryptionKey));
        }

        _key = [.. keyEncryptionKey];
    }

    /// <inheritdoc/>
    public byte[] Protect(byte[] plain, string purpose)
    {
        var result = new byte[NonceSize + TagSize + plain.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), System.Text.Encoding.UTF8.GetBytes(purpose));
        return result;
    }

    /// <inheritdoc/>
    public byte[] Unprotect(byte[] wrapped, string purpose)
    {
        if (wrapped.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("The wrapped secret is too short.");
        }

        var plain = new byte[wrapped.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(wrapped.AsSpan(0, NonceSize), wrapped.AsSpan(NonceSize + TagSize), wrapped.AsSpan(NonceSize, TagSize), plain, System.Text.Encoding.UTF8.GetBytes(purpose));
        return plain;
    }
}
