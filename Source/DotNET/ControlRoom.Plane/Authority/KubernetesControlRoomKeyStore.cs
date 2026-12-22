// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Text;
using k8s;
using k8s.Autorest;
using k8s.Models;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// Keeps the authority in a Kubernetes Secret, created once with the create call that only one caller wins.
/// </summary>
/// <param name="kubernetes">The Kubernetes client.</param>
/// <param name="name">The name of the Secret.</param>
/// <param name="namespaceName">The namespace of the Secret.</param>
public class KubernetesControlRoomKeyStore(IKubernetes kubernetes, string name, string namespaceName) : IControlRoomKeyStore
{
    const string CertificateKey = "tls.crt";
    const string PrivateKey = "tls.key";

    /// <inheritdoc/>
    public async Task<ControlRoomKeys?> Load(CancellationToken cancellationToken)
    {
        try
        {
            var secret = await kubernetes.CoreV1.ReadNamespacedSecretAsync(name, namespaceName, cancellationToken: cancellationToken);
            return secret.Data is not null && secret.Data.TryGetValue(CertificateKey, out var certificate) && secret.Data.TryGetValue(PrivateKey, out var key)
                ? new(Encoding.UTF8.GetString(certificate), Encoding.UTF8.GetString(key))
                : null;
        }
        catch (HttpOperationException exception) when (exception.Response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> TryCreate(ControlRoomKeys keys, CancellationToken cancellationToken)
    {
        var secret = new V1Secret
        {
            Metadata = new V1ObjectMeta { Name = name, NamespaceProperty = namespaceName },
            Type = "kubernetes.io/tls",
            Data = new Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                [CertificateKey] = Encoding.UTF8.GetBytes(keys.CertificatePem),
                [PrivateKey] = Encoding.UTF8.GetBytes(keys.PrivateKeyPem),
            },
        };

        try
        {
            await kubernetes.CoreV1.CreateNamespacedSecretAsync(secret, namespaceName, cancellationToken: cancellationToken);
            return true;
        }
        catch (HttpOperationException exception) when (exception.Response.StatusCode == HttpStatusCode.Conflict)
        {
            return false;
        }
    }
}
