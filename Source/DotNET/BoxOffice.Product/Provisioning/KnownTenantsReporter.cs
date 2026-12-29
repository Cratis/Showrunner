// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.BoxOffice.Offering;
using Cratis.Showrunner.BoxOffice.Offering.Declaration;
using Cratis.Showrunner.BoxOffice.Tenancy;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

/// <summary>
/// Reports the tenants the product has to the operator, so the operator knows every tenant and not only the ones it registered itself.
/// </summary>
/// <param name="tenants">The event stores of the product's tenants.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
/// <param name="offering">The offering the product declares, which names the operator the report is addressed to.</param>
[Singleton]
public class KnownTenantsReporter(TenantEventStores tenants, TimeProvider time, ILogger<KnownTenantsReporter> logger, IOptions<OfferingOptions>? offering = null)
{
    /// <summary>
    /// The stream the report is appended to.
    /// </summary>
    public const string Stream = "tenants";

    /// <summary>
    /// Gets the tenants of a product from the namespaces of its event store: every namespace but the default one is a tenant.
    /// </summary>
    /// <param name="namespaces">The namespaces of the product's event store.</param>
    /// <returns>The tenants, in order.</returns>
    public static IReadOnlyList<KnownTenant> TenantsOf(IEnumerable<Cratis.Chronicle.EventStoreNamespaceName> namespaces) =>
        [.. namespaces
            .Where(@namespace => !string.Equals(@namespace.Value, Cratis.Chronicle.EventStoreNamespaceName.Default.Value, StringComparison.Ordinal))
            .Select(@namespace => new KnownTenant(@namespace.Value, @namespace.Value))
            .OrderBy(tenant => tenant.TenantId.Value, StringComparer.Ordinal)];

    /// <summary>
    /// Gets the key that makes one report of the same tenants on the same day appended once.
    /// </summary>
    /// <param name="known">The tenants.</param>
    /// <param name="day">The day.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(IEnumerable<KnownTenant> known, DateOnly day)
    {
        var identity = string.Join('\n', known.Select(tenant => $"{tenant.TenantId.Value}={tenant.Name.Value}").Order(StringComparer.Ordinal));
        return new($"known-tenants-{day:O}-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}");
    }

    /// <summary>
    /// Reports the tenants the product has now.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> for the work.</param>
    /// <returns>A <see cref="Task"/> for continuation.</returns>
    /// <exception cref="KnownTenantsNotReported">The outbox refused the report.</exception>
    public async Task Report(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(offering?.Value.OperatorAudience))
        {
            logger.NoOperatorToReportTo();
            return;
        }

        var stores = await tenants.All(cancellationToken);
        var root = stores[0];
        var known = TenantsOf(await root.GetNamespaces(cancellationToken));

        // A product that has no tenant yet has nothing to say: the operator is not told that it knows none.
        if (known.Count == 0)
        {
            return;
        }

        using var audience = offering.Value.AddressedToOperator();
        var result = await root.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            Stream,
            new TenantsKnown(known),
            KeyFor(known, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)));

        if (!result.IsSuccess && !result.WasAlreadyAppended && !result.HasIdempotencyConflicts)
        {
            throw new KnownTenantsNotReported(result);
        }

        if (result.IsSuccess)
        {
            logger.Reported(known.Count);
        }
    }
}
