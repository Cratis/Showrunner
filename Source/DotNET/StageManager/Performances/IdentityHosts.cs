// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The names the per-application Cratis Identity of a <see cref="Performance"/> answers to over HTTPS, and what its certificate authority is called.
/// </summary>
/// <param name="Authority">What the certificate authority is called.</param>
/// <param name="Names">The names of the Service, the shortest first.</param>
public record IdentityHosts(string Authority, IReadOnlyList<string> Names)
{
    /// <summary>
    /// Gets the names of a Performance's Cratis Identity.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The names.</returns>
    public static IdentityHosts For(Performance performance)
    {
        var service = PerformanceNames.For(performance).Identity;
        var @namespace = performance.Metadata.NamespaceProperty;
        return new($"{@namespace}/{performance.Metadata.Name} identity authority", [service, $"{service}.{@namespace}", $"{service}.{@namespace}.svc", $"{service}.{@namespace}.svc.cluster.local"]);
    }
}
