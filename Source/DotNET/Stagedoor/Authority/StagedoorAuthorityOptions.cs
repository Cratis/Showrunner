// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// The settings of an authority.
/// </summary>
public sealed class StagedoorAuthorityOptions
{
    /// <summary>
    /// Gets or sets the trust domain every identity belongs to.
    /// </summary>
    public string TrustDomain { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the https address a component enrolls and renews at. It goes into every code.
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how long an enrollment can be redeemed.
    /// </summary>
    public TimeSpan EnrollmentLifetime { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Gets or sets how long an issued certificate lasts. Short, because it is the revocation: a revoked environment cannot renew.
    /// </summary>
    public TimeSpan CertificateLifetime { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Gets or sets how long the root lasts.
    /// </summary>
    public TimeSpan RootLifetime { get; set; } = TimeSpan.FromDays(3650);
}
