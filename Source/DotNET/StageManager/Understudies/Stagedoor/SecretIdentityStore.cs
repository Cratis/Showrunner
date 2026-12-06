// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.Stagedoor.Client;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Keeps the identity of an Understudy in a Secret of its namespace.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="namespace">The namespace.</param>
/// <param name="name">The name of the Secret.</param>
/// <param name="cancellationToken">The cancellation token.</param>
public sealed class SecretIdentityStore(IUnderstudyCluster cluster, string @namespace, string name, CancellationToken cancellationToken) : IIdentityStore
{
    const string Pfx = "identity.pfx";
    const string Password = "identity.pw";
    const string Root = "root";
    const string Endpoint = "endpoint";
    const string Role = "role";

    /// <inheritdoc/>
    public async Task<StoredIdentity?> Load()
    {
        var pfx = await cluster.GetSecretValueAsync(@namespace, name, Pfx, cancellationToken);
        var password = await cluster.GetSecretValueAsync(@namespace, name, Password, cancellationToken);
        var root = await cluster.GetSecretValueAsync(@namespace, name, Root, cancellationToken);
        var endpoint = await cluster.GetSecretValueAsync(@namespace, name, Endpoint, cancellationToken);
        var role = await cluster.GetSecretValueAsync(@namespace, name, Role, cancellationToken);
        if (string.IsNullOrEmpty(pfx) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(root) || string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(role))
        {
            return null;
        }

        var certificate = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(pfx), password, X509KeyStorageFlags.Exportable);
        return new(certificate, Convert.FromBase64String(root), endpoint, role);
    }

    /// <inheritdoc/>
    public async Task Save(StoredIdentity identity)
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var secret = new V1Secret
        {
            Metadata = new() { Name = name, NamespaceProperty = @namespace },
            Type = "Opaque",
            StringData = new Dictionary<string, string>
            {
                [Pfx] = Convert.ToBase64String(identity.Certificate.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, password)),
                [Password] = password,
                [Root] = Convert.ToBase64String(identity.Root),
                [Endpoint] = identity.Endpoint,
                [Role] = identity.Role
            }
        };
        await cluster.ApplyAsync(secret, cancellationToken);
    }
}
