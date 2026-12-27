// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A further service AuthProxy routes one path prefix to, next to the application, such as an OAuth authorization server that shares the application's public origin.
/// </summary>
public class AuthProxyService
{
    /// <summary>
    /// Gets or sets a name for the service, unique within the proxy.
    /// </summary>
    [Required]
    [Description("A name for the service, unique within the proxy: lower-case letters and digits, starting with a letter. It may not be application or lobby, which the operator uses.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path prefix the service answers for.
    /// </summary>
    [Required]
    [Description("The path prefix the service answers for, such as /connect/authorize. A rooted path of literal segments. Every request under it goes to the service, and the application keeps every other path.")]
    public string PathPrefix { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the service.
    /// </summary>
    [Required]
    [Description("The address of the service, an http or https URL, such as http://identity.apps.svc.cluster.local/. AuthProxy forwards to it as backend and frontend. Keep the service reachable only from AuthProxy.")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the paths served to callers without a session.
    /// </summary>
    [Description("Paths under the prefix served to callers that have no session, because clients and not a browser call them, such as /connect/token. A path not listed stays behind the sign-in.")]
    public IList<string> AnonymousPaths { get; set; } = [];

    /// <summary>
    /// Gets or sets the anonymous paths on which the caller's Authorization header is forwarded.
    /// </summary>
    [Description("The anonymousPaths on which AuthProxy forwards the Authorization header the caller sent, unchanged and unchecked, because the service validates the credential in it itself. Every identity and tenant header is still removed. Needs AuthProxy 3.9.0 or later.")]
    public IList<string> PassCallerAuthorizationPaths { get; set; } = [];

    /// <summary>
    /// Gets or sets whether the service is reached without choosing a tenant.
    /// </summary>
    [Description("Whether the service is reached without choosing a tenant first. Default false. A service that signs the person in is tenantless, because the person is not in an organization yet.")]
    public bool Tenantless { get; set; }
}
