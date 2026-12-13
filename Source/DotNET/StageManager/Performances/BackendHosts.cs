// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The names the certificates of the hop from AuthProxy to the application are issued for.
/// </summary>
/// <param name="Authority">The common name of the certificate authority.</param>
/// <param name="Application">The DNS names of the application's Service, the short one first.</param>
/// <param name="AuthProxy">The DNS names of AuthProxy's Service, the short one first.</param>
public record BackendHosts(string Authority, IReadOnlyList<string> Application, IReadOnlyList<string> AuthProxy)
{
    /// <summary>
    /// Gets the names for a Performance.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The names.</returns>
    public static BackendHosts For(Performance performance)
    {
        var names = PerformanceNames.For(performance);
        var @namespace = performance.Metadata.NamespaceProperty;
        return new($"{@namespace}/{names.Performance} backend authority", ServiceNames(names.Application, @namespace), ServiceNames(names.AuthProxy, @namespace));
    }

    static string[] ServiceNames(string service, string @namespace) =>
        [service, $"{service}.{@namespace}", $"{service}.{@namespace}.svc", $"{service}.{@namespace}.svc.cluster.local"];
}
