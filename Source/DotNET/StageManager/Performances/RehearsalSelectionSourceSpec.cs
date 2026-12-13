// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A live source of the operator lock that AuthProxy polls.
/// </summary>
public class RehearsalSelectionSourceSpec
{
    /// <summary>
    /// The key of the credential in its Secret when none is named.
    /// </summary>
    public const string DefaultCredentialKey = "credential";

    /// <summary>
    /// Gets or sets the address AuthProxy polls.
    /// </summary>
    [Required]
    [Description("The absolute https URL AuthProxy polls for the lock, without user information or fragment.")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Secret holding the credential AuthProxy identifies the environment with.
    /// </summary>
    [Required]
    [Description("The Secret holding the credential AuthProxy sends as a bearer token: 32 to 4096 visible ASCII characters. The key defaults to credential.")]
    public SecretKeyReference Credential { get; set; } = new();

    /// <summary>
    /// Gets the Secret key that holds the credential of a source.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <returns>The Secret and its key.</returns>
    public static ResolvedSecretRef CredentialOf(RehearsalSelectionSourceSpec source) =>
        new(source.Credential.Name, string.IsNullOrEmpty(source.Credential.Key) ? DefaultCredentialKey : source.Credential.Key);
}
