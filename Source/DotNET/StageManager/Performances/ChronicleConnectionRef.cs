// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Where the Chronicle connection string is: one key of an existing Secret.
/// </summary>
/// <param name="SecretName">The name of the Secret.</param>
/// <param name="Key">The key within the Secret.</param>
/// <param name="HasAuthority">Whether the Secret also holds the certificate authority that issued the Chronicle server's certificate, under <see cref="AuthorityKey"/>.</param>
public record ChronicleConnectionRef(string SecretName, string Key, bool HasAuthority = false)
{
    /// <summary>
    /// The key a connection Secret holds the certificate authority of the Chronicle server in, as the Chronicle operator writes it.
    /// </summary>
    public const string AuthorityKey = "ca.crt";

    /// <summary>
    /// The name of the file the certificate authority gets inside a mounted folder.
    /// </summary>
    public const string AuthorityFileName = "chronicle-ca.crt";

    /// <summary>
    /// The key a connection Secret uses when the Performance names none.
    /// </summary>
    public const string DefaultKey = "connectionString";

    /// <summary>
    /// The name of the file the connection string gets inside a mounted folder.
    /// </summary>
    public const string FileName = "Cratis__Chronicle__ConnectionString";

    /// <summary>
    /// The settings that make a workload's Chronicle client validate the server's certificate against the authority in a folder.
    /// </summary>
    /// <param name="folder">The folder the Secret is mounted in.</param>
    /// <returns>The environment variables, empty when the Secret holds no authority.</returns>
    public IReadOnlyDictionary<string, string> Validation(string folder) => HasAuthority
        ? new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Cratis__Chronicle__Tls__CaCertificatePath"] = $"{folder}/{AuthorityFileName}",
            ["Cratis__Chronicle__Tls__SkipCertificateValidation"] = "false"
        }
        : new Dictionary<string, string>(StringComparer.Ordinal);
}
