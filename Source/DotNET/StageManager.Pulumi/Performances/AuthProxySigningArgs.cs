// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// The key AuthProxy signs the identity it forwards to a service of its own with, such as Cratis Identity, which verifies it with the same key.
/// </summary>
public sealed class AuthProxySigningArgs
{
    /// <summary>
    /// Gets the identifier of the key at the receiver: 1 to 64 letters, digits, underscores or hyphens.
    /// </summary>
    public required string KeyId { get; init; }

    /// <summary>
    /// Gets the audience the receiver verifies the proof for.
    /// </summary>
    public required string Audience { get; init; }

    /// <summary>
    /// Gets the Secret holding the key: exactly 32 random bytes, standard base64 encoded. Its key defaults to <c>secret</c>.
    /// </summary>
    public required SecretReferenceArgs Secret { get; init; }

    /// <summary>
    /// Builds the spec of the signing.
    /// </summary>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec() =>
        SpecExtensions.NewSpec()
            .Put("keyId", KeyId)
            .Put("audience", Audience)
            .PutObject("secret", SpecExtensions.SecretReference(Secret.Name, Secret.Key));
}
