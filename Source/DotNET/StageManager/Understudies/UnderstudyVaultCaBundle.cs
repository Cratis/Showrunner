// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// A reference to the public CA certificates of the Vault, in the Understudy's namespace.
/// </summary>
public class UnderstudyVaultCaBundle
{
    /// <summary>
    /// The key that holds the bundle when the reference names none.
    /// </summary>
    public const string DefaultKey = "ca.crt";

    /// <summary>
    /// Gets or sets the name of the Secret holding the bundle, when a ConfigMap is not used.
    /// </summary>
    [Description("The name of the Secret in the Understudy's namespace that holds the bundle. Give this or configMapName, not both.")]
    public string SecretName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the ConfigMap holding the bundle, when a Secret is not used.
    /// </summary>
    [Description("The name of the ConfigMap in the Understudy's namespace that holds the bundle in data. Give this or secretName, not both.")]
    public string ConfigMapName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the key holding the bundle, or null to use <see cref="DefaultKey"/>.
    /// </summary>
    [Description("The key holding the PEM CA bundle. Defaults to ca.crt.")]
    public string? Key { get; set; }

    /// <summary>
    /// Gets the key the bundle is read from.
    /// </summary>
    /// <returns>The key or its default.</returns>
    public string KeyOrDefault() => Key ?? DefaultKey;
}
