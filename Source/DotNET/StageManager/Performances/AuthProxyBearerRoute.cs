// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A path AuthProxy opens to callers that present an access token instead of signing in with a browser, such as an MCP client signed in
/// through Cratis Identity. AuthProxy validates the token against the issuer and the audience before it forwards anything.
/// </summary>
public class AuthProxyBearerRoute
{
    /// <summary>
    /// Gets or sets the path prefix the route covers, for example <c>/mcp</c>.
    /// </summary>
    [Required]
    [Description("The path prefix the route covers, for example /mcp. Requests under it carry an access token instead of a browser session.")]
    public string PathPrefix { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the exact issuer of the access tokens.
    /// </summary>
    [Required]
    [Description("The exact issuer of the access tokens, an https address, written the way the issuer signs it into every token.")]
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token types accepted from the issuer.
    /// </summary>
    [Description("The token types accepted from the issuer, from the typ header of the token. Defaults to at+jwt, the access token type of RFC 9068.")]
    public IList<string> TokenTypes { get; set; } = ["at+jwt"];

    /// <summary>
    /// Gets or sets the audiences of which a token must carry one.
    /// </summary>
    [Description("The audiences of which a token must carry one. A token for another resource is refused.")]
    public IList<string> Audiences { get; set; } = [];

    /// <summary>
    /// Gets or sets the claim that names the tenant the token is for.
    /// </summary>
    [Description("The claim that names the tenant the token is for. Omit when the token carries none.")]
    public string? TenantClaimType { get; set; }

    /// <summary>
    /// Gets or sets whether the token is accepted on the issuer's word, without asking the application who the caller is.
    /// </summary>
    [Description("Whether the token is accepted without asking the application who the caller is, because the issuer has already identified them. The application then trusts the principal and tenant AuthProxy forwards.")]
    public bool AcceptWithoutIdentityVerification { get; set; }

    /// <summary>
    /// Gets or sets the address of the protected resource metadata a refused caller is pointed to.
    /// </summary>
    [Description("The address of the OAuth protected resource metadata (RFC 9728) that a refused caller is pointed to in the WWW-Authenticate header, so a client can find where to sign in.")]
    public string? ResourceMetadataUrl { get; set; }

    /// <summary>
    /// Gets or sets the path on the application that lists the organizations a person belongs to, so AuthProxy chooses the organization per request.
    /// </summary>
    [Description("The path on the application, such as /api/internal/organizations, that answers which organizations the token's person belongs to and which is their default, as {\"default\":\"id\",\"organizations\":[{\"id\":\"...\",\"name\":\"...\"}]}. When set, AuthProxy chooses the organization each request works in (the one named in the X-Organization header, else the person's default, else their only one), refuses one the person is not a member of, and forwards it as the tenant, so one token works in every organization. Needs AuthProxy 2.73.0 or later.")]
    public string? OrganizationsEndpoint { get; set; }
}
