// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

/// <summary>
/// Tears down a tenant the operator is closing, because its organization is being deleted. It is optional: a product
/// that implements it, and registers it with its services, is told.
/// </summary>
public interface IClosingTenants
{
    /// <summary>
    /// Tears the tenant down. The operator is told nothing back, and the call can be repeated, so tearing down a tenant
    /// that is gone must change nothing.
    /// </summary>
    /// <param name="tenant">The tenant that is closing.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> for the work.</param>
    /// <returns>A <see cref="Task"/> for continuation.</returns>
    Task Closing(TenantId tenant, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tears the tenant down when the closing carries an origin. Box Office calls this overload instead of
    /// <see cref="Closing(TenantId, CancellationToken)"/>. Use the origin to refuse work that belongs to the closed registration.
    /// The default forwards to the tenant-only method so products that do not implement this overload are unaffected.
    /// </summary>
    /// <param name="tenant">The tenant that is closing.</param>
    /// <param name="origin">
    /// The operator's reference to where the closing tenant's registration came from, passed unchanged. It is the same on
    /// every delivery of one closing and different for every registration, even when the tenant name is reused.
    /// </param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> for the work.</param>
    /// <returns>A <see cref="Task"/> for continuation.</returns>
    Task Closing(TenantId tenant, OriginReference origin, CancellationToken cancellationToken = default) =>
        Closing(tenant, cancellationToken);
}
