// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Produces AuthProxy's application contract (<c>Cratis:AuthProxy:Application</c>) for a Performance. The structure becomes environment variables; every value that comes from the Cratis environment, and the generated onboarding settings, become files in a mounted Secret that <c>SecretsDirectory</c> points at.
/// </summary>
public static class AuthProxyContract
{
    /// <summary>
    /// Where the Secret of AuthProxy is mounted.
    /// </summary>
    public const string SecretsDirectory = "/run/secrets/cratis";

    /// <summary>
    /// Where the custom pages are mounted.
    /// </summary>
    public const string PagesDirectory = "/mnt/pages";

    /// <summary>
    /// Where the data protection key ring is mounted.
    /// </summary>
    public const string KeysDirectory = "/keys";

    /// <summary>
    /// The prefix of the only tenant resolution AuthProxy is given.
    /// </summary>
    public const string TenantResolution = $"{Root}TenantResolutions__0__";

    /// <summary>
    /// The name AuthProxy knows the application by.
    /// </summary>
    public const string ApplicationService = "application";

    /// <summary>
    /// The name of the service in AuthProxy that serves Ante's pages under <see cref="LobbyPath"/>.
    /// </summary>
    public const string LobbyService = "lobby";

    /// <summary>
    /// The name of the service in AuthProxy that forwards the invitation calls on the public host to Ante.
    /// </summary>
    public const string LobbyInviteService = "lobbyinvite";

    /// <summary>
    /// The name of the service in AuthProxy that forwards the requests for the invitation token's keys on the public host to Ante.
    /// </summary>
    public const string LobbyKeysService = "lobbykeys";

    /// <summary>
    /// The path on the public host AuthProxy posts its invitation calls to, which Ante answers.
    /// </summary>
    public const string LobbyInvitePath = "/_invite";

    /// <summary>
    /// The path on the public host AuthProxy reads the keys of the invitation token from, which Ante answers.
    /// </summary>
    public const string LobbyKeysPath = "/.well-known/ante";

    /// <summary>
    /// The prefix of the role authorities AuthProxy asks for the application.
    /// </summary>
    public const string RoleAuthorities = $"{ServicesPrefix}RoleAuthorities__";

    const string Prefix = "Cratis__AuthProxy__Application__";
    const string Root = "Cratis__AuthProxy__";
    const string ServicesPrefix = $"Cratis__AuthProxy__Services__{ApplicationService}__";
    const string LobbyServicePrefix = $"Cratis__AuthProxy__Services__{LobbyService}__";
    const string Selection = $"{Root}Rehearsals__Selection__";

    /// <summary>
    /// Gets the environment variables, which hold structure only and never a value from the Cratis environment.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, string> EnvironmentVariables(Performance performance)
    {
        var spec = performance.Spec;
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{Prefix}Onboarding"] = spec.Onboarding.Enabled ? "true" : "false",

            // Development allows HTTP; nothing in a cluster is allowed to.
            [$"{Prefix}Development"] = "false",
            [$"{Prefix}SecretsDirectory"] = SecretsDirectory,

            // A path served without a session is matched as it was sent: one with an encoded slash, a dot segment or an empty segment is refused, as the
            // service behind may read it as another path than AuthProxy did.
            [$"{Root}RequireCanonicalAnonymousPaths"] = "true"
        };

        for (var index = 0; index < spec.AuthProxy.Providers.Count; index++)
        {
            var provider = spec.AuthProxy.Providers[index];
            variables[$"{Prefix}Providers__{index}__Kind"] = provider.Kind.ToString();
            variables[$"{Prefix}Providers__{index}__Identity"] = provider.Identity;
        }

        if (!string.IsNullOrWhiteSpace(spec.Environment.Name))
        {
            variables[$"{Prefix}EnvironmentName"] = spec.Environment.Name;
        }

        for (var index = 0; index < spec.AuthProxy.TrustedProxies.Count; index++)
        {
            variables[$"{Root}Ingress__TrustedProxies__{index}"] = spec.AuthProxy.TrustedProxies[index];
        }

        AddTenancy(variables, performance);
        AddRequiredClaims(variables, spec.AuthProxy.RequiredClaims);
        AddBearerRoutes(variables, spec.AuthProxy.BearerRoutes);
        AddServices(variables, spec.AuthProxy.Services);
        AddPublicPaths(variables, ServicesPrefix, spec.AuthProxy.AnonymousPaths, spec.AuthProxy.PassCallerAuthorizationPaths);
        AddRoleAuthorities(variables, spec.AuthProxy.RoleAuthorities);
        if (spec.AuthProxy.Pages is not null)
        {
            variables[$"{Root}PagesPath"] = PagesDirectory;
        }

        if (spec.AuthProxy.DataProtection is not null)
        {
            variables[$"{Root}DataProtectionKeysPath"] = KeysDirectory;
        }

        if (spec.Onboarding.Enabled)
        {
            // The contract only takes HTTPS for its lobby addresses, and Ante is in the cluster: its own Service is
            // where the invitation paths on the public host are routed to. The environment's key still wins.
            var ante = $"http://{PerformanceNames.For(performance).Ante}:{spec.Onboarding.Port}/";
            variables[$"{Root}Invite__Lobby__Backend__BaseUrl"] = ante;

            // Ante's pages, under the lobby's path: an invited person sets up their account there before they belong to an
            // organization, so the service is tenantless. The application keeps every other path.
            variables[$"{LobbyServicePrefix}Backend__BaseUrl"] = ante;
            variables[$"{LobbyServicePrefix}Frontend__BaseUrl"] = ante;
            variables[$"{LobbyServicePrefix}PathPrefix"] = LobbyPath.Value;
            variables[$"{LobbyServicePrefix}Tenantless"] = "true";
            variables[$"{ServicesPrefix}Default"] = "true";

            // AuthProxy posts its invitation calls to the public host and reads the token's keys from it, and nothing but AuthProxy answers on that
            // host: it forwards both paths to Ante. Ante checks the proof each call carries in its Authorization header, so that header is passed on
            // the invitation path, and no identity or tenant header a caller sent reaches Ante on either.
            AddLobbyService(variables, LobbyInviteService, LobbyInvitePath, ante, passCallerAuthorization: true);
            AddLobbyService(variables, LobbyKeysService, LobbyKeysPath, ante, passCallerAuthorization: false);

            // Binding an invitation to the invited address is opt-in. AuthProxy only sends the verified email when it
            // binds, and Ante then requires it (AnteContract): both sides are on together or both off.
            if (spec.Onboarding.AttestedProviders.Count > 0 && spec.Onboarding.RequireRecipientEmail)
            {
                variables[$"{Root}Invite__RequireVerifiedEmail"] = "true";
            }
        }

        AddApplicationService(variables, performance);
        AddRehearsals(variables, performance);
        return variables;
    }

    /// <summary>
    /// Determines whether the tenant list is served by the application, on its Service: AuthProxy then calls it over the signed hop, as the application accepts no identity that is not signed.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>True when the tenant list is on the application and the hop is signed.</returns>
    public static bool TenantListIsOnApplication(Performance performance) =>
        ForwardedIdentityContract.IsSigned(performance.Spec)
        && Uri.TryCreate(performance.Spec.AuthProxy.Tenancy?.TenantsEndpoint, UriKind.Absolute, out var endpoint)
        && BackendHosts.For(performance).Application.Contains(endpoint.IdnHost, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the Secret references of the keys AuthProxy signs its calls to the role authorities and the tenant endpoint with.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The variables the keys reach AuthProxy in, with the Secret key each is read from.</returns>
    public static IReadOnlyDictionary<string, ResolvedSecretRef> SigningSecretVariables(Performance performance)
    {
        Dictionary<string, ResolvedSecretRef> secrets = new(StringComparer.Ordinal);
        var authorities = performance.Spec.AuthProxy.RoleAuthorities;
        for (var index = 0; index < authorities.Count; index++)
        {
            if (authorities[index].ForwardedIdentity is { } signing)
            {
                var secret = AuthProxySigning.SecretOf($"{ServicesPrefix}RoleAuthorities__{index}__ForwardedIdentity__", signing);
                secrets[secret.Key] = secret.Value;
            }
        }

        if (performance.Spec.AuthProxy.Tenancy?.ForwardedIdentity is { } tenancy && !TenantListIsOnApplication(performance))
        {
            var secret = AuthProxySigning.SecretOf($"{TenantResolution}Options__ForwardedIdentity__", tenancy);
            secrets[secret.Key] = secret.Value;
        }

        return secrets;
    }

    /// <summary>
    /// Gets the files of the Secret: one per environment key, the key as the file name.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="environment">The resolved Cratis environment.</param>
    /// <param name="keys">The generated signing keys.</param>
    /// <returns>The file contents by file name.</returns>
    public static IReadOnlyDictionary<string, string> SecretFiles(Performance performance, ResolvedEnvironment environment, SigningKeyState keys)
    {
        var spec = performance.Spec;
        var files = environment.Values
            .Where(pair => EnvironmentKeys.IsForAuthProxy(pair.Key, spec))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        // What the spec names wins over the environment: the operator reads it, so it is the one that is current.
        foreach (var provider in spec.AuthProxy.Providers.Where(provider => provider.Scopes.Count > 0))
        {
            files[$"{EnvironmentKeys.ProvidersPrefix}{provider.Identity}.scopes"] = string.Join(',', provider.Scopes);
        }

        if (!spec.Onboarding.Enabled)
        {
            return files;
        }

        // The operator knows these better than the environment does, so they win.
        var publicUrl = PublicEndpoint.AddressOf(spec);
        var identity = OnboardingIdentity.For(performance);
        files["onboarding.stageUrl"] = $"{publicUrl}/_invite/stage";
        files["onboarding.exchangeUrl"] = $"{publicUrl}/_invite/exchange";
        files["onboarding.tokenMetadataUrl"] = $"{publicUrl}/.well-known/ante/invitation-token";
        files["onboarding.issuer"] = identity.Issuer;
        files["onboarding.audience"] = identity.Audience;
        files["onboarding.lobbyFrontendBaseUrl"] = $"{publicUrl}{LobbyPath.Value}/";
        files["onboarding.attestation.issuer"] = identity.AttestationIssuer;
        files["onboarding.attestation.audience"] = identity.Issuer;
        files["onboarding.attestation.keyId"] = keys.Attestation.Current.KeyId;
        files["onboarding.attestation.privateKeyPem"] = keys.Attestation.Current.PrivateKeyPem;
        return files;
    }

    /// <summary>
    /// Points AuthProxy at the application: it forwards only to the services it is told about, and the application is the one service, backend and frontend alike, reached on its in-cluster Service.
    /// </summary>
    /// <param name="variables">The variables to add to.</param>
    /// <param name="performance">The Performance.</param>
    static void AddApplicationService(Dictionary<string, string> variables, Performance performance)
    {
        if (performance.Spec.AuthProxy.Upstream is { } upstream)
        {
            AddUpstream(variables, upstream);
            return;
        }

        var port = PublishedStageContract.IsPublished(performance.Spec) ? PublishedStageContract.Port : performance.Spec.Application.Port;
        var address = ForwardedIdentityContract.IsSigned(performance.Spec)
            ? ForwardedIdentityContract.ApplicationAddress(performance)
            : $"http://{PerformanceNames.For(performance).Application}:{port}/";
        variables[$"{ServicesPrefix}Backend__BaseUrl"] = address;
        variables[$"{ServicesPrefix}Frontend__BaseUrl"] = address;

        // The replicas are found through the headless Service; requests keep the BaseUrl's host, which the hop's certificate is for.
        if (performance.Spec.AuthProxy.StickyRouting)
        {
            variables[$"{ServicesPrefix}Backend__StickyRouting__Enabled"] = "true";
            variables[$"{ServicesPrefix}Backend__StickyRouting__ReplicaHost"] = PerformanceNames.For(performance).ApplicationReplicas;
        }
    }

    static void AddUpstream(Dictionary<string, string> variables, AuthProxyUpstreamSpec upstream)
    {
        variables[$"{ServicesPrefix}Frontend__BaseUrl"] = upstream.Url;
        if (upstream.ThirdParty)
        {
            // It has no /.cratis/me to ask who is calling: AuthProxy only decides who may get in.
            variables[$"{ServicesPrefix}ResolveIdentityDetails"] = "false";
            return;
        }

        variables[$"{ServicesPrefix}Backend__BaseUrl"] = upstream.Url;
    }

    static void AddRehearsals(Dictionary<string, string> variables, Performance performance)
    {
        // Only the signed hop carries a rehearsal, so the lock stays closed for anything else.
        if (!ForwardedIdentityContract.IsSigned(performance.Spec))
        {
            return;
        }

        var rehearsals = performance.Spec.Rehearsals;
        variables[$"{Selection}Enabled"] = rehearsals.Selection ? "true" : "false";
        variables[$"{Selection}Service"] = ApplicationService;
        if (rehearsals.SelectionSource is { } source)
        {
            variables[$"{Selection}Source__Url"] = source.Url;
        }
    }

    static void AddTenancy(Dictionary<string, string> variables, Performance performance)
    {
        var tenancy = performance.Spec.AuthProxy.Tenancy;
        if (!string.IsNullOrWhiteSpace(tenancy?.TenantsEndpoint))
        {
            variables[$"{TenantResolution}Strategy"] = "Selection";
            variables[$"{TenantResolution}Options__TenantsEndpoint"] = TenantListIsOnApplication(performance)
                ? new Uri(new Uri(ForwardedIdentityContract.ApplicationAddress(performance)), new Uri(tenancy.TenantsEndpoint).PathAndQuery).AbsoluteUri
                : tenancy.TenantsEndpoint;
            if (tenancy.ForwardedIdentity is { } signing && !TenantListIsOnApplication(performance))
            {
                Merge(variables, AuthProxySigning.Variables($"{TenantResolution}Options__ForwardedIdentity__", signing));
            }
        }
        else if (!string.IsNullOrWhiteSpace(tenancy?.TenantId))
        {
            variables[$"{TenantResolution}Strategy"] = "Default";
            variables[$"{TenantResolution}Options__TenantId"] = tenancy.TenantId;
        }
    }

    static void AddServices(Dictionary<string, string> variables, IList<AuthProxyService> services)
    {
        if (services.Count == 0)
        {
            return;
        }

        // A second service takes the plain catch-all routes from the application unless it says it keeps them.
        variables[$"{ServicesPrefix}Default"] = "true";
        foreach (var service in services)
        {
            var prefix = $"Cratis__AuthProxy__Services__{service.Name}__";
            variables[$"{prefix}PathPrefix"] = service.PathPrefix;
            variables[$"{prefix}Backend__BaseUrl"] = service.Url;
            variables[$"{prefix}Frontend__BaseUrl"] = service.Url;
            AddPublicPaths(variables, prefix, service.AnonymousPaths, service.PassCallerAuthorizationPaths);
            if (service.Tenantless)
            {
                variables[$"{prefix}Tenantless"] = "true";
            }
        }
    }

    static void AddPublicPaths(Dictionary<string, string> variables, string prefix, IList<string> anonymousPaths, IList<string> passCallerAuthorizationPaths)
    {
        for (var index = 0; index < anonymousPaths.Count; index++)
        {
            variables[$"{prefix}AnonymousPaths__{index}"] = anonymousPaths[index];
        }

        for (var index = 0; index < passCallerAuthorizationPaths.Count; index++)
        {
            variables[$"{prefix}PassCallerAuthorizationPaths__{index}"] = passCallerAuthorizationPaths[index];
        }
    }

    static void AddLobbyService(Dictionary<string, string> variables, string name, string path, string ante, bool passCallerAuthorization)
    {
        var prefix = $"Cratis__AuthProxy__Services__{name}__";
        variables[$"{prefix}PathPrefix"] = path;
        variables[$"{prefix}Backend__BaseUrl"] = ante;
        variables[$"{prefix}Frontend__BaseUrl"] = ante;
        variables[$"{prefix}Tenantless"] = "true";
        AddPublicPaths(variables, prefix, [path], passCallerAuthorization ? [path] : []);
    }

    static void AddBearerRoutes(Dictionary<string, string> variables, IList<AuthProxyBearerRoute> routes)
    {
        for (var index = 0; index < routes.Count; index++)
        {
            var route = routes[index];
            var prefix = $"{ServicesPrefix}BearerRoutes__{index}__";
            variables[$"{prefix}PathPrefix"] = route.PathPrefix;
            variables[$"{prefix}Issuers__0__Issuer"] = route.Issuer;
            for (var type = 0; type < route.TokenTypes.Count; type++)
            {
                variables[$"{prefix}Issuers__0__TokenTypes__{type}"] = route.TokenTypes[type];
            }

            for (var audience = 0; audience < route.Audiences.Count; audience++)
            {
                variables[$"{prefix}Audiences__{audience}"] = route.Audiences[audience];
            }

            if (!string.IsNullOrWhiteSpace(route.TenantClaimType))
            {
                variables[$"{prefix}TenantClaimType"] = route.TenantClaimType;
            }

            if (route.AcceptWithoutIdentityVerification)
            {
                variables[$"{prefix}AcceptWithoutIdentityVerification"] = "true";
            }

            if (!string.IsNullOrWhiteSpace(route.ResourceMetadataUrl))
            {
                variables[$"{prefix}ResourceMetadataUrl"] = route.ResourceMetadataUrl;
            }

            if (!string.IsNullOrWhiteSpace(route.OrganizationsEndpoint))
            {
                variables[$"{prefix}Organizations__Endpoint"] = route.OrganizationsEndpoint;
            }
        }
    }

    static void AddRoleAuthorities(Dictionary<string, string> variables, IList<AuthProxyRoleAuthority> authorities)
    {
        for (var index = 0; index < authorities.Count; index++)
        {
            var authority = authorities[index];
            var prefix = $"{ServicesPrefix}RoleAuthorities__{index}__";
            variables[$"{prefix}Name"] = authority.Name;
            variables[$"{prefix}Url"] = authority.Url;
            if (!string.IsNullOrWhiteSpace(authority.IdentityVerification))
            {
                variables[$"{prefix}IdentityVerification"] = authority.IdentityVerification;
            }

            if (!string.IsNullOrWhiteSpace(authority.Timeout))
            {
                variables[$"{prefix}Timeout"] = authority.Timeout;
            }

            if (authority.ForwardedIdentity is { } signing)
            {
                Merge(variables, AuthProxySigning.Variables($"{prefix}ForwardedIdentity__", signing));
            }
        }
    }

    static void Merge(Dictionary<string, string> target, IReadOnlyDictionary<string, string> source)
    {
        foreach (var (name, value) in source)
        {
            target[name] = value;
        }
    }

    static void AddRequiredClaims(Dictionary<string, string> variables, IList<AuthProxyRequiredClaim> claims)
    {
        for (var index = 0; index < claims.Count; index++)
        {
            var prefix = $"{Root}Authorization__RequiredClaims__{index}__";
            variables[$"{prefix}Claim"] = claims[index].Claim;
            for (var value = 0; value < claims[index].AnyOf.Count; value++)
            {
                variables[$"{prefix}AnyOf__{value}"] = claims[index].AnyOf[value];
            }
        }
    }
}
