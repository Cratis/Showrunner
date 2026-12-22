// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Understudies;

/// <summary>
/// A PEM CA bundle for the Vault from an existing Secret or ConfigMap in the Understudy's namespace.
/// </summary>
public sealed class UnderstudyVaultCaBundleArgs
{
    /// <summary>
    /// Gets the name of the existing Secret holding the bundle, when a ConfigMap is not used.
    /// </summary>
    public string? SecretName { get; init; }

    /// <summary>
    /// Gets the name of the existing ConfigMap holding the bundle in data, when a Secret is not used.
    /// </summary>
    public string? ConfigMapName { get; init; }

    /// <summary>
    /// Gets the key holding the bundle, or null for the operator's default (ca.crt).
    /// </summary>
    public string? Key { get; init; }

    /// <summary>
    /// Builds the reference in the Understudy spec.
    /// </summary>
    /// <returns>The reference.</returns>
    internal Dictionary<string, object> ToSpec() => SpecExtensions.NewSpec()
        .Put("secretName", SecretName)
        .Put("configMapName", ConfigMapName)
        .Put("key", Key);
}
