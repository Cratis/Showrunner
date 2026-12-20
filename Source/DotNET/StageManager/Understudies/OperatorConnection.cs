// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Selects the Chronicle connection for Understudy work done in Stage Manager.
/// </summary>
public static class OperatorConnection
{
    /// <summary>
    /// Gets the connection Secret for a target Chronicle or the registered operator client of a Production.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production, if found.</param>
    /// <returns>The Secret name, or null if no connection is available.</returns>
    public static string? SecretNameOf(Understudy understudy, Production? production)
    {
        if (understudy.Spec.Target is { } target)
        {
            // Stage Manager cannot bootstrap its own client in a Chronicle it does not run.
            return string.IsNullOrEmpty(target.ChronicleConnectionSecretName) ? null : target.ChronicleConnectionSecretName;
        }

        return production is null ? null : ChronicleOperatorClient.ConnectionSecretNameOf(production);
    }

    /// <summary>
    /// Reads the selected connection and attaches the Production CA to operator connections.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production, if found.</param>
    /// <param name="cluster">The cluster that holds the Secrets.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The connection, or null if it cannot be configured.</returns>
    internal static async Task<ChronicleConnectionLease?> ReadAsync(Understudy understudy, Production? production, IUnderstudyCluster cluster, CancellationToken cancellationToken)
    {
        var @namespace = understudy.Metadata.NamespaceProperty;
        if (SecretNameOf(understudy, production) is not { } secret ||
            await cluster.GetSecretValueAsync(@namespace, secret, ProductionSecretReference.DefaultKey, cancellationToken) is not { Length: > 0 } connection)
        {
            return null;
        }

        if (understudy.Spec.Target is not null)
        {
            return new(connection);
        }

        var names = ProductionNames.For(production!);
        var authority = await cluster.GetSecretValueAsync(names.Namespace, names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, cancellationToken);
        return string.IsNullOrWhiteSpace(authority) ? null : ChronicleConnectionLease.ForProduction(connection, authority);
    }
}
