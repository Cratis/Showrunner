// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The key AuthProxy signs the identity it forwards to a service of its own with, such as Cratis Identity, which verifies it with the same key.
/// </summary>
public class AuthProxySigning
{
    /// <summary>
    /// The key of the secret in its Secret when none is named.
    /// </summary>
    public const string DefaultSecretKey = "secret";

    /// <summary>
    /// Gets or sets the identifier of the key at the receiver.
    /// </summary>
    [Required]
    [Description("The identifier of the key at the receiver: 1 to 64 letters, digits, underscores or hyphens.")]
    public string KeyId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience the proof is for.
    /// </summary>
    [Required]
    [Description("The audience the receiver verifies the proof for.")]
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Secret holding the key.
    /// </summary>
    [Required]
    [Description("The Secret holding the key: exactly 32 random bytes, standard base64 encoded. The key within it defaults to secret. Use a key of its own: never one of another audience.")]
    public SecretKeyReference Secret { get; set; } = new();

    /// <summary>
    /// Gets the environment variables of a signing block, below a prefix: the secret itself is not among them.
    /// </summary>
    /// <param name="prefix">The prefix of the block, ending in a double underscore.</param>
    /// <param name="signing">The signing.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, string> Variables(string prefix, AuthProxySigning signing) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{prefix}KeyId"] = signing.KeyId,
            [$"{prefix}Audience"] = signing.Audience
        };

    /// <summary>
    /// Gets the Secret key that holds the key of a signing, by the variable the secret reaches AuthProxy in.
    /// </summary>
    /// <param name="prefix">The prefix of the block, ending in a double underscore.</param>
    /// <param name="signing">The signing.</param>
    /// <returns>The variable and its Secret reference.</returns>
    public static KeyValuePair<string, ResolvedSecretRef> SecretOf(string prefix, AuthProxySigning signing) =>
        new($"{prefix}SecretBase64", new(signing.Secret.Name, string.IsNullOrEmpty(signing.Secret.Key) ? DefaultSecretKey : signing.Secret.Key));
}
