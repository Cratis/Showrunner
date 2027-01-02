// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Creates the NetworkPolicy that lets AuthProxy reach the identity providers it signs people in with.
/// </summary>
/// <remarks>
/// A namespace that denies egress by default leaves AuthProxy unable to exchange the code of a sign-in with the provider, so the sign-in
/// times out. A provider is a public address, so AuthProxy may connect to the public internet on 443, never to the private ranges, and to
/// the pods of its own Performance and the name lookup, as the application does.
/// </remarks>
public static class AuthProxyEgressPolicy
{
    /// <summary>
    /// Creates the NetworkPolicy.
    /// </summary>
    /// <param name="performance">The Performance that owns it.</param>
    /// <returns>The NetworkPolicy, or null when AuthProxy does not run or has no identity provider.</returns>
    public static V1NetworkPolicy? Create(Performance performance)
    {
        var authProxy = performance.Spec.AuthProxy;
        if (!authProxy.Enabled || authProxy.Providers.Count == 0)
        {
            return null;
        }

        return new()
        {
            ApiVersion = "networking.k8s.io/v1",
            Kind = "NetworkPolicy",
            Metadata = PerformanceMetadata.Create(performance, PerformanceNames.For(performance).AuthProxyEgressPolicy, "authproxy"),
            Spec = new()
            {
                PodSelector = new() { MatchLabels = PerformanceMetadata.Labels(performance, "authproxy") },
                PolicyTypes = ["Egress"],
                Egress =
                [
                    new()
                    {
                        To = [new() { NamespaceSelector = new() { MatchLabels = new Dictionary<string, string> { ["kubernetes.io/metadata.name"] = "kube-system" } } }],
                        Ports = [new() { Port = 53, Protocol = "UDP" }, new() { Port = 53, Protocol = "TCP" }]
                    },
                    new() { To = [new() { PodSelector = new() }] },
                    new()
                    {
                        To = [new() { IpBlock = new() { Cidr = "0.0.0.0/0", Except = [.. ApplicationEgressPolicy.PrivateRanges] } }],
                        Ports = [new() { Port = 443, Protocol = "TCP" }]
                    }
                ]
            }
        };
    }
}
