// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Downloads;

namespace Cratis.Showrunner.StageManager.Understudies.Recovery;

/// <summary>
/// Keeps the Secret that holds the recovery certificate up to date when an Understudy takes its certificate from the operator.
/// The operator publishes the public certificate to the inbox of the Chronicle the Understudy backs up. The private key stays where it was made.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="inbox">Reads the inbox.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class RecoveryCertificate(IUnderstudyCluster cluster, IUnderstudyInbox inbox, ILogger<RecoveryCertificate> logger)
{
    /// <summary>
    /// Brings the certificate Secret in line with the certificate the operator published. A failure is logged and leaves the Secret as it was, so the keys keep being
    /// encrypted to the certificate they were.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the Secret has been checked.</returns>
    public async Task EnsureAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Keys is not { CertificateFromOperator: true } keys ||
            understudy.Spec.Reporting is not { } reporting)
        {
            return;
        }

        var name = understudy.Metadata.Name;
        try
        {
            var destination = reporting.All().FirstOrDefault(candidate => candidate.InboxSequence.Length > 0);
            if (destination is null)
            {
                return;
            }

            var @namespace = understudy.Metadata.NamespaceProperty;
            var production = understudy.Spec.Target?.ToProduction(@namespace) ?? await cluster.GetProductionAsync(@namespace, understudy.Spec.ProductionRef, cancellationToken);
            if (OperatorConnection.SecretNameOf(understudy, production) is not { } secret ||
                await cluster.GetSecretValueAsync(@namespace, secret, ProductionSecretReference.DefaultKey, cancellationToken) is not { Length: > 0 } connection)
            {
                return;
            }

            var pem = await inbox.ReadRecoveryCertificateAsync(connection, destination.EventStore, destination.Namespace, destination.InboxSequence, understudy.Spec.NameOfProduction(), cancellationToken);
            if (string.IsNullOrWhiteSpace(pem) || pem.Contains("PRIVATE KEY", StringComparison.Ordinal))
            {
                return;
            }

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
