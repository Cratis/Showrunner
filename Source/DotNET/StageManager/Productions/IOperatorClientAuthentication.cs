// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Verifies that Chronicle accepts the operator client credential.
/// </summary>
public interface IOperatorClientAuthentication
{
    /// <summary>
    /// Requests a fresh token from the Production's Chronicle using the operator credential.
    /// </summary>
    /// <param name="names">The names of the Production.</param>
    /// <param name="clientSecret">The operator client secret.</param>
    /// <param name="certificateAuthority">The Production's CA bundle in PEM.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the credential authenticated.</returns>
    Task<bool> AuthenticatesAsync(ProductionNames names, string clientSecret, string certificateAuthority, CancellationToken cancellationToken);
}
