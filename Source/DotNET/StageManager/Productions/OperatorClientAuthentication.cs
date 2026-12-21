// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using Cratis.Chronicle.Connections;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Checks the credential against the token endpoint without using a cached token or needing an event store.
/// Chronicle's bootstrap registers a missing client but does not replace the credential of an existing client.
/// </summary>
internal sealed class OperatorClientAuthentication : IOperatorClientAuthentication
{
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    public async Task<bool> AuthenticatesAsync(ProductionNames names, string clientSecret, string certificateAuthority, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        var authorities = new X509Certificate2Collection();
        try
        {
            authorities.ImportFromPem(certificateAuthority);
            if (authorities.Count == 0)
            {
                return false;
            }

            // The headless Service resolves to ready pods and its name is on the Production certificate.
            using var provider = new OAuthTokenProvider(
                new ChronicleServerAddress(names.ChronicleHost, ChronicleWorkload.Port),
                ChronicleOperatorClient.ClientId,
                clientSecret,
                skipTlsValidation: false,
                NullLogger<OAuthTokenProvider>.Instance,
                authorities);
            return !string.IsNullOrEmpty(await provider.GetAccessToken(timeout.Token));
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Readiness records that authentication could not be verified, without including credential or endpoint response data.
            return false;
        }
        finally
        {
            foreach (var authority in authorities)
            {
                authority.Dispose();
            }
        }
    }
}
