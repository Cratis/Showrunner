// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// A path AuthProxy opens to callers that present an access token issued by Cratis Identity instead of signing in, for example <c>/mcp</c>.
/// </summary>
public sealed class BearerRouteArgs
{
    /// <summary>
    /// Gets the path prefix the route covers.
    /// </summary>
    public required string PathPrefix { get; init; }

    /// <summary>
    /// Gets the exact issuer of the access tokens.
    /// </summary>
    public required string Issuer { get; init; }

    /// <summary>
    /// Gets the token types accepted from the issuer, or none for the default, <c>at+jwt</c>.
    /// </summary>
    public IList<string> TokenTypes { get; init; } = [];

    /// <summary>
    /// Gets the audiences of which a token must carry one.
    /// </summary>
    public required IList<string> Audiences { get; init; }

    /// <summary>
    /// Gets the claim that names the tenant the token is for, or null when it carries none.
    /// </summary>
    public string? TenantClaimType { get; init; }

    /// <summary>
    /// Gets whether the token is accepted without asking the application who the caller is.
    /// </summary>
    public bool AcceptWithoutIdentityVerification { get; init; }

    /// <summary>
    /// Gets the address of the protected resource metadata a refused caller is pointed to, or null for none.
    /// </summary>
    public string? ResourceMetadataUrl { get; init; }

    /// <summary>
    /// Gets the path on the application that lists the organizations a person belongs to, or null to keep the token's own tenant.
    /// </summary>
    /// <remarks>
    /// When set, AuthProxy (2.73.0 or later) chooses the organization each request works in, so one token works in every organization the person belongs to.
    /// </remarks>
    public string? OrganizationsEndpoint { get; init; }

    /// <summary>
    /// Builds the spec of the route.
    /// </summary>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec() =>
        SpecExtensions.NewSpec()
            .Put("pathPrefix", PathPrefix)
            .Put("issuer", Issuer)
            .PutList("tokenTypes", TokenTypes)
            .PutList("audiences", Audiences)
            .Put("tenantClaimType", TenantClaimType)
            .PutWhenTrue("acceptWithoutIdentityVerification", AcceptWithoutIdentityVerification)
            .Put("resourceMetadataUrl", ResourceMetadataUrl)
            .Put("organizationsEndpoint", OrganizationsEndpoint);
}
