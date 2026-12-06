// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Keeps the Secret that holds the recovery certificate up to date when an Understudy takes its certificate from Cratis Direct.
/// Only the public certificate crosses the link. The private key stays where it was made.
/// </summary>
/// <param name="identities">The Stagedoor identities.</param>
/// <param name="gateway">The gateway to Cratis Direct.</param>
/// <param name="cluster">The cluster.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class StagedoorRecoveryCertificate(IStagedoorIdentities identities, IStagedoorGateway gateway, IUnderstudyCluster cluster, ILogger<StagedoorRecoveryCertificate> logger)
{
    /// <summary>
    /// Brings the certificate Secret in line with the certificate Cratis Direct holds. A failure is logged and leaves the Secret as it was, so the keys keep being encrypted to the certificate they were.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the Secret has been checked.</returns>
    public async Task EnsureAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Keys is not { CertificateFromStagedoor: true } keys)
        {
            return;
        }

        var name = understudy.Metadata.Name;
        try
        {
            var identity = await identities.GetAsync(understudy, cancellationToken);
            if (identity is null)
            {
                return;
            }

            var pem = await gateway.ReadRecoveryCertificateAsync(identity, cancellationToken);
            if (string.IsNullOrWhiteSpace(pem) || pem.Contains("PRIVATE KEY", StringComparison.Ordinal))
            {
                return;
            }

            var @namespace = understudy.Metadata.NamespaceProperty;
            var secretName = keys.CertificateSecretNameOf(name);
            var key = keys.CertificateSecret.Key ?? UnderstudyKeys.DefaultCertificateKey;
            var current = await cluster.GetSecretValueAsync(@namespace, secretName, key, cancellationToken);
            if (string.Equals(current?.Trim(), pem.Trim(), StringComparison.Ordinal))
            {
                return;
            }

            await cluster.ApplyAsync(
                new V1Secret
                {
                    Metadata = new() { Name = secretName, NamespaceProperty = @namespace },
                    Type = "Opaque",
                    StringData = new Dictionary<string, string> { [key] = pem.Trim() + "\n" }
                },
                cancellationToken);
            logger.RecoveryCertificateKept(name);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.RecoveryCertificateFailed(name, exception.GetType().Name);
        }
    }
}
