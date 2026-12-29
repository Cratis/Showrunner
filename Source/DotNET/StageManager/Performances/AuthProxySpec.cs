// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The AuthProxy that fronts an application.
/// </summary>
public class AuthProxySpec
{
    /// <summary>
    /// Gets or sets whether AuthProxy runs. On when the application has authentication.
    /// </summary>
    [Description("Whether AuthProxy runs. On when the application has authentication.")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets whether AuthProxy signs the identity it forwards to the application.
    /// </summary>
    [Description("Whether AuthProxy signs the identity it forwards to the application, which then accepts no identity that is not signed: identity headers that reach it any other way are not believed. Default false. The operator generates the key and the certificates of the hop. For an application the Performance runs that verifies with Cratis Arc and reads Kestrel's endpoints from configuration; not a gateway or a published Stage application. Opening rehearsals signs the hop too.")]
    public bool SignForwardedIdentity { get; set; }

    /// <summary>
    /// Gets or sets whether AuthProxy keeps each browser on one replica of the application.
    /// </summary>
    [Description("Whether AuthProxy keeps each browser on one replica of the application, with a signed affinity cookie. Default false. Turn it on when the application keeps per-replica state for a browser, such as Arc live queries over server-sent events, whose subscriptions must reach the replica that holds the stream. The operator adds a headless Service that names the ready replicas. Not for a gateway.")]
    public bool StickyRouting { get; set; }

    /// <summary>
    /// Gets or sets the AuthProxy image.
    /// </summary>
    [Description("The AuthProxy image.")]
    public string Image { get; set; } = "cratis/authproxy:latest";

    /// <summary>
    /// Gets or sets the port AuthProxy listens on.
    /// </summary>
    [Description("The port AuthProxy listens on.")]
    public int Port { get; set; } = 8080;

    /// <summary>
    /// Gets or sets the number of replicas.
    /// </summary>
    [Description("The number of replicas.")]
    public int Replicas { get; set; } = 1;

    /// <summary>
    /// Gets or sets the identity providers. The values each needs come from the environment.
    /// </summary>
    [Description("The identity providers. The values each needs come from the environment.")]
    public IList<AuthProxyProvider> Providers { get; set; } = [];

    /// <summary>
    /// Gets or sets how the tenant of a request is resolved. Omit to leave it to AuthProxy's default.
    /// </summary>
    [Description("How the tenant of a request is resolved. Omit to leave it to AuthProxy's default.")]
    public AuthProxyTenancySpec? Tenancy { get; set; }

    /// <summary>
    /// Gets or sets the claims the caller must carry. All of them are required.
    /// </summary>
    [Description("The claims the caller must carry before anything is forwarded. Every entry must be satisfied; the values of one entry are alternatives.")]
    public IList<AuthProxyRequiredClaim> RequiredClaims { get; set; } = [];

    /// <summary>
    /// Gets or sets the paths opened to callers that present an access token instead of signing in.
    /// </summary>
    [Description("Paths opened to callers that present an access token, such as an MCP client signed in through Cratis Identity, instead of a browser session. AuthProxy validates the token before it forwards anything.")]
    public IList<AuthProxyBearerRoute> BearerRoutes { get; set; } = [];

    /// <summary>
    /// Gets or sets the paths of the application served to callers without a session.
    /// </summary>
    [Description("Paths of the application served to callers that have no session, because the application checks a proof of its own on them, such as a signed link or a webhook. Each is a rooted path of literal segments and covers everything under it. AuthProxy forwards no identity, tenant or Authorization header on them, also not one the caller sent. A path not listed stays behind the sign-in.")]
    public IList<string> AnonymousPaths { get; set; } = [];

    /// <summary>
    /// Gets or sets the anonymous paths of the application on which the caller's Authorization header is forwarded.
    /// </summary>
    [Description("The anonymousPaths on which AuthProxy forwards the Authorization header the caller sent, unchanged and unchecked, because the application validates the credential in it itself. Every identity and tenant header is still removed. Needs AuthProxy 3.9.0 or later.")]
    public IList<string> PassCallerAuthorizationPaths { get; set; } = [];

    /// <summary>
    /// Gets or sets the further services AuthProxy routes a path prefix to, next to the application.
    /// </summary>
    [Description("Further services AuthProxy routes a path prefix to, next to the application, such as an OAuth authorization server that shares the application's public origin. The application keeps every other path.")]
    public IList<AuthProxyService> Services { get; set; } = [];

    /// <summary>
    /// Gets or sets the services asked for the roles of the person who signed in.
    /// </summary>
    [Description("Services AuthProxy asks for the roles of the person who signed in, such as the role authority of the application's Cratis Identity. AuthProxy unions the roles with the ones the identity provider gave and forwards them with the rest of the identity. Needs AuthProxy 2.78.0 or later.")]
    public IList<AuthProxyRoleAuthority> RoleAuthorities { get; set; } = [];

    /// <summary>
    /// Gets or sets the custom pages. Omit to keep AuthProxy's built-in pages.
    /// </summary>
    [Description("The custom pages AuthProxy shows. Omit to keep its built-in pages.")]
    public AuthProxyPagesSpec? Pages { get; set; }

    /// <summary>
    /// Gets or sets where the data protection key ring lives. Omit to keep it in the pod.
    /// </summary>
    [Description("Where the data protection key ring lives, so sessions survive a restart. Omit to keep it in the pod, where a restart signs everyone out.")]
    public AuthProxyDataProtectionSpec? DataProtection { get; set; }

    /// <summary>
    /// Gets or sets the peers whose forwarded headers AuthProxy believes.
    /// </summary>
    [Description("The addresses or CIDR ranges of the peers AuthProxy believes when they say which client and scheme a request came from through X-Forwarded-For and X-Forwarded-Proto: the ingress controller or load balancer in front of it, such as 10.0.0.0/8. Without one, forwarded headers are ignored, and a sign-in callback is built with the http scheme the ingress terminated.")]
    public IList<string> TrustedProxies { get; set; } = [];

    /// <summary>
    /// Gets or sets the resources of the AuthProxy container.
    /// </summary>
    [Description("The resource requests and limits of the AuthProxy container. Omit to set none.")]
    public ResourcesSpec? Resources { get; set; }

    /// <summary>
    /// Gets or sets the existing Service AuthProxy fronts instead of an application. Naming one makes the Performance a gateway.
    /// </summary>
    [Description("An existing Service AuthProxy fronts instead of an application. Naming one makes the Performance a gateway: only AuthProxy runs, and application, onboarding and chronicle are not used.")]
    public AuthProxyUpstreamSpec? Upstream { get; set; }
}
