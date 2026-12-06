// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor;

/// <summary>
/// Who a certificate names: <c>spiffe://&lt;trust-domain&gt;/customer/&lt;guid&gt;/&lt;role&gt;/default</c>. The environment is the Guid Direct minted for it, never a name. The shape is the one Chronicle already reads for its own kernels (<c>customer/subject/kernel/instance</c>), so a kernel identity issued here is one Chronicle recognizes.
/// </summary>
/// <param name="TrustDomain">The trust domain of the authority.</param>
/// <param name="Environment">The Guid of the environment.</param>
/// <param name="Role">The role of the component.</param>
public readonly record struct StagedoorIdentity(string TrustDomain, Guid Environment, string Role)
{
    /// <summary>
    /// Writes the identity as the URI a certificate carries.
    /// </summary>
    /// <returns>The URI.</returns>
    public string Format() => $"spiffe://{TrustDomain}/customer/{Environment:D}/{Role}/default";

    /// <summary>
    /// Parses the URI of a certificate.
    /// </summary>
    /// <param name="uri">The URI.</param>
    /// <param name="identity">The identity, when it parses.</param>
    /// <returns>True when it is an identity of this shape.</returns>
    public static bool TryParse(string? uri, out StagedoorIdentity identity)
    {
        identity = default;
        const string scheme = "spiffe://";
        if (uri?.StartsWith(scheme, StringComparison.Ordinal) != true)
        {
            return false;
        }

        var parts = uri[scheme.Length..].Split('/');
        if (parts.Length != 5 || parts[0].Length == 0 || parts[1] != "customer" || !Guid.TryParseExact(parts[2], "D", out var environment) || !StagedoorRole.IsValid(parts[3]) || parts[4] != "default")
        {
            return false;
        }

        identity = new(parts[0], environment, parts[3]);
        return true;
    }
}
