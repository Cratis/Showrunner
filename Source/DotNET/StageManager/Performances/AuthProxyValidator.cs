// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Finds what is wrong with the AuthProxy settings of a <see cref="Performance"/>, the gateway mode included.
/// </summary>
public static class AuthProxyValidator
{
    static readonly string[] _reservedPrefixes = ["/.cratis", "/api"];
    static readonly string[] _reservedNames = [AuthProxyContract.ApplicationService, AuthProxyContract.LobbyService, AuthProxyContract.LobbyInviteService, AuthProxyContract.LobbyKeysService];
    static readonly string[] _lobbyPrefixes = [LobbyPath.Value, AuthProxyContract.LobbyInvitePath, AuthProxyContract.LobbyKeysPath];

    /// <summary>
    /// Adds the problems with the AuthProxy settings.
    /// </summary>
    /// <param name="spec">The spec.</param>
    /// <param name="problems">The list to add to.</param>
    public static void Validate(PerformanceSpec spec, ICollection<string> problems)
    {
        var proxy = spec.AuthProxy;
        ValidateGateway(spec, problems);
        if (proxy.SignForwardedIdentity && !ForwardedIdentityContract.CanSign(spec))
        {
            problems.Add("authProxy.signForwardedIdentity needs authProxy.enabled in front of an application the Performance runs, not a gateway or a published Stage application: the operator configures both ends of the signed hop.");
        }

        ValidateTenancy(proxy.Tenancy, problems);
        ValidateRequiredClaims(proxy.RequiredClaims, problems);
        ValidateBearerRoutes(proxy.BearerRoutes, problems);
        ValidateServices(proxy.Services, problems);
        ValidatePublicPaths(proxy, problems);
        ValidateRoleAuthorities(proxy.RoleAuthorities, problems);
        ValidateProviderDetails(proxy.Providers, problems);
        foreach (var peer in proxy.TrustedProxies.Where(peer => !IsAddressOrNetwork(peer)))
        {
            problems.Add($"authProxy.trustedProxies '{peer}' is not an IP address or a CIDR range such as 10.0.0.0/8.");
        }

        if (proxy.Pages is { } pages && string.IsNullOrWhiteSpace(pages.ConfigMapRef.Name))
        {
            problems.Add("authProxy.pages.configMapRef.name is required.");
        }

        if (proxy.DataProtection is { } protection)
        {
            if (string.IsNullOrWhiteSpace(protection.ClaimName))
            {
                problems.Add("authProxy.dataProtection.claimName is required.");
            }

            if (proxy.Replicas != 1)
            {
                problems.Add("authProxy.replicas must be 1 with authProxy.dataProtection: the key ring is one ReadWriteOnce claim.");
            }
        }
    }

    static void ValidateGateway(PerformanceSpec spec, ICollection<string> problems)
    {
        if (spec.AuthProxy.Upstream is not { } upstream)
        {
            return;
        }

        if (!spec.AuthProxy.Enabled)
        {
            problems.Add("authProxy.upstream needs authProxy.enabled: a gateway is AuthProxy in front of a Service.");
        }

        if (!IsHttpUrl(upstream.Url))
        {
            problems.Add("authProxy.upstream.url must be an absolute http or https URL.");
        }

        if (spec.Onboarding.Enabled)
        {
            problems.Add("authProxy.upstream and onboarding exclude each other: a gateway has no Ante.");
        }

        if (spec.AuthProxy.StickyRouting)
        {
            problems.Add("authProxy.stickyRouting and authProxy.upstream exclude each other: a gateway has no replicas of the Performance's own to keep a browser on.");
        }

        if (spec.ProductionRef is not null || spec.Chronicle is not null)
        {
            problems.Add("authProxy.upstream and productionRef or chronicle exclude each other: a gateway does not use Chronicle.");
        }

        if (!string.IsNullOrWhiteSpace(spec.Application.Image) || spec.Application.Published is not null || spec.Application.Sinks.Count > 0 || spec.Application.Graph || spec.Application.EventStores.Count > 0)
        {
            problems.Add("authProxy.upstream and application exclude each other: a gateway runs no application.");
        }
    }

    static void ValidateTenancy(AuthProxyTenancySpec? tenancy, ICollection<string> problems)
    {
        if (tenancy is null)
        {
            return;
        }

        var hasTenant = !string.IsNullOrWhiteSpace(tenancy.TenantId);
        var hasEndpoint = !string.IsNullOrWhiteSpace(tenancy.TenantsEndpoint);
        if (tenancy.FromIdentity)
        {
            if (hasTenant || hasEndpoint || tenancy.ForwardedIdentity is not null)
            {
                problems.Add("authProxy.tenancy.fromIdentity replaces tenantId, tenantsEndpoint and forwardedIdentity: the operator derives them from the service.");
            }

            return;
        }

        if (hasTenant && hasEndpoint)
        {
            problems.Add("authProxy.tenancy takes tenantId or tenantsEndpoint, not both.");
        }
        else if (!hasTenant && !hasEndpoint)
        {
            problems.Add("authProxy.tenancy needs tenantId, tenantsEndpoint or fromIdentity; omit it to leave tenancy to AuthProxy.");
        }
        else if (hasEndpoint && !IsHttpUrl(tenancy.TenantsEndpoint!))
        {
            problems.Add("authProxy.tenancy.tenantsEndpoint must be an absolute http or https URL.");
        }

        if (tenancy.ForwardedIdentity is { } signing)
        {
            if (!hasEndpoint)
            {
                problems.Add("authProxy.tenancy.forwardedIdentity signs the call to tenantsEndpoint, so it needs one.");
            }

            ValidateSigning(signing, "authProxy.tenancy.forwardedIdentity", problems);
        }
    }

    static void ValidateSigning(AuthProxySigning signing, string path, ICollection<string> problems)
    {
        if (string.IsNullOrWhiteSpace(signing.KeyId) || signing.KeyId.Length > 64 || !signing.KeyId.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-'))
        {
            problems.Add($"{path} needs a keyId of 1 to 64 letters, digits, underscores or hyphens.");
        }

        if (string.IsNullOrWhiteSpace(signing.Audience))
        {
            problems.Add($"{path} needs an audience.");
        }

        if (string.IsNullOrWhiteSpace(signing.Secret.Name))
        {
            problems.Add($"{path} needs the Secret that holds the key.");
        }
    }

    static void ValidateRequiredClaims(IList<AuthProxyRequiredClaim> claims, ICollection<string> problems)
    {
        foreach (var claim in claims)
        {
            if (string.IsNullOrWhiteSpace(claim.Claim))
            {
                problems.Add("authProxy.requiredClaims may not hold an entry without a claim.");
            }
            else if (claim.AnyOf.Any(string.IsNullOrWhiteSpace))
            {
                problems.Add($"authProxy.requiredClaims '{claim.Claim}' may not hold an empty value.");
            }
        }
    }

    static void ValidateServices(IList<AuthProxyService> services, ICollection<string> problems)
    {
        foreach (var service in services)
        {
            var name = string.IsNullOrWhiteSpace(service.Name) ? "an entry without a name" : $"'{service.Name}'";
            if (!IsServiceName(service.Name) || _reservedNames.Contains(service.Name, StringComparer.Ordinal))
            {
                problems.Add($"authProxy.services {name} needs a name of lower-case letters and digits that starts with a letter, and is not one the operator uses ({string.Join(", ", _reservedNames)}).");
            }

            if (!IsLiteralPath(service.PathPrefix) || service.PathPrefix == "/")
            {
                problems.Add($"authProxy.services {name} needs a pathPrefix of literal segments that starts with / and is not the whole site.");
            }
            else if (_reservedPrefixes.Any(reserved => service.PathPrefix.Equals(reserved, StringComparison.OrdinalIgnoreCase) || service.PathPrefix.StartsWith(reserved + "/", StringComparison.OrdinalIgnoreCase)) || service.PathPrefix.StartsWith("/signin-", StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"authProxy.services {name} may not cover a path AuthProxy owns (/.cratis, /signin-*, /api).");
            }
            else if (IsUnder(service.PathPrefix, AuthProxyContract.LobbyInvitePath) || IsUnder(service.PathPrefix, AuthProxyContract.LobbyKeysPath))
            {
                problems.Add($"authProxy.services {name} may not cover a path of the invitations ({AuthProxyContract.LobbyInvitePath}, {AuthProxyContract.LobbyKeysPath}), which AuthProxy forwards to Ante.");
            }

            if (!IsHttpUrl(service.Url))
            {
                problems.Add($"authProxy.services {name} needs a url that is an absolute http or https address.");
            }

            foreach (var path in service.AnonymousPaths)
            {
                if (!IsLiteralPath(path) || (IsLiteralPath(service.PathPrefix) && !(path.Equals(service.PathPrefix, StringComparison.OrdinalIgnoreCase) || path.StartsWith(service.PathPrefix + "/", StringComparison.OrdinalIgnoreCase))))
                {
                    problems.Add($"authProxy.services {name} lists the anonymous path '{path}', which must be a rooted path under its pathPrefix.");
                }
            }

            foreach (var path in service.PassCallerAuthorizationPaths.Where(path => !service.AnonymousPaths.Contains(path, StringComparer.OrdinalIgnoreCase)))
            {
                problems.Add($"authProxy.services {name} passes the caller's Authorization header on '{path}', which must be one of its anonymousPaths.");
            }
        }

        foreach (var duplicate in services.GroupBy(service => service.Name, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            problems.Add($"authProxy.services names '{duplicate.Key}' more than once.");
        }

        foreach (var duplicate in services.Where(service => !string.IsNullOrWhiteSpace(service.PathPrefix)).GroupBy(service => service.PathPrefix, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
        {
            problems.Add($"authProxy.services names the pathPrefix '{duplicate.Key}' more than once.");
        }
    }

    static void ValidatePublicPaths(AuthProxySpec proxy, ICollection<string> problems)
    {
        foreach (var path in proxy.AnonymousPaths)
        {
            if (!IsLiteralPath(path) || path == "/")
            {
                problems.Add($"authProxy.anonymousPaths '{path}' must be a rooted path of literal segments that is not the whole site.");
            }
            else if (IsUnder(path, "/.cratis") || path.StartsWith("/signin-", StringComparison.OrdinalIgnoreCase) || _lobbyPrefixes.Any(prefix => IsUnder(path, prefix)))
            {
                problems.Add($"authProxy.anonymousPaths '{path}' may not cover a path AuthProxy or the lobby owns (/.cratis, /signin-*, {string.Join(", ", _lobbyPrefixes)}).");
            }
        }

        foreach (var path in proxy.PassCallerAuthorizationPaths.Where(path => !proxy.AnonymousPaths.Contains(path, StringComparer.OrdinalIgnoreCase)))
        {
            problems.Add($"authProxy.passCallerAuthorizationPaths '{path}' must be one of authProxy.anonymousPaths.");
        }
    }

    static bool IsUnder(string path, string prefix) =>
        path.Equals(prefix, StringComparison.OrdinalIgnoreCase) || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);

    static bool IsLiteralPath(string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && path.StartsWith('/')
        && (path == "/" || !path.EndsWith('/'))
        && !path.Contains("//", StringComparison.Ordinal)
        && path.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-' or '.' or '_' or '~')
        && !path.Split('/').Any(segment => segment == "." || segment == "..");

    static bool IsServiceName(string? name) =>
        !string.IsNullOrEmpty(name) && char.IsAsciiLetterLower(name[0]) && name.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c));

    static void ValidateBearerRoutes(IList<AuthProxyBearerRoute> routes, ICollection<string> problems)
    {
        foreach (var route in routes)
        {
            var name = string.IsNullOrWhiteSpace(route.PathPrefix) ? "an entry without a pathPrefix" : $"'{route.PathPrefix}'";
            if (string.IsNullOrWhiteSpace(route.PathPrefix) || !route.PathPrefix.StartsWith('/') || route.PathPrefix == "/")
            {
                problems.Add($"authProxy.bearerRoutes {name} needs a pathPrefix that starts with / and is not the whole site.");
            }

            if (!IsHttpsUrl(route.Issuer))
            {
                problems.Add($"authProxy.bearerRoutes {name} needs an issuer that is an absolute https URL.");
            }

            if (route.Audiences.Count == 0 || route.Audiences.Any(string.IsNullOrWhiteSpace))
            {
                problems.Add($"authProxy.bearerRoutes {name} needs at least one audience and no empty one.");
            }

            if (route.TokenTypes.Any(string.IsNullOrWhiteSpace))
            {
                problems.Add($"authProxy.bearerRoutes {name} may not hold an empty token type.");
            }

            if (!string.IsNullOrWhiteSpace(route.ResourceMetadataUrl) && !IsHttpsUrl(route.ResourceMetadataUrl))
            {
                problems.Add($"authProxy.bearerRoutes {name} needs a resourceMetadataUrl that is an absolute https URL.");
            }

            if (!string.IsNullOrWhiteSpace(route.OrganizationsEndpoint) && (!route.OrganizationsEndpoint.StartsWith('/') || route.OrganizationsEndpoint.StartsWith("//", StringComparison.Ordinal) || route.OrganizationsEndpoint.Contains("://", StringComparison.Ordinal)))
            {
                problems.Add($"authProxy.bearerRoutes {name} needs an organizationsEndpoint that is a path on the application, starting with /.");
            }
        }

        foreach (var duplicate in routes.Where(route => !string.IsNullOrWhiteSpace(route.PathPrefix)).GroupBy(route => route.PathPrefix, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            problems.Add($"authProxy.bearerRoutes names the pathPrefix '{duplicate.Key}' more than once.");
        }
    }

    static void ValidateRoleAuthorities(IList<AuthProxyRoleAuthority> authorities, ICollection<string> problems)
    {
        foreach (var authority in authorities)
        {
            var name = string.IsNullOrWhiteSpace(authority.Name) ? "an entry without a name" : $"'{authority.Name}'";
            if (string.IsNullOrWhiteSpace(authority.Name))
            {
                problems.Add("authProxy.roleAuthorities needs a name on every entry.");
            }

            if (!IsHttpUrl(authority.Url))
            {
                problems.Add($"authProxy.roleAuthorities {name} needs a url that is an absolute http or https address.");
            }

            if (authority.IdentityVerification is { } verification && verification is not ("BestEffort" or "Required"))
            {
                problems.Add($"authProxy.roleAuthorities {name} needs an identityVerification of BestEffort or Required.");
            }

            if (!string.IsNullOrWhiteSpace(authority.Timeout) && !TimeSpan.TryParse(authority.Timeout, System.Globalization.CultureInfo.InvariantCulture, out _))
            {
                problems.Add($"authProxy.roleAuthorities {name} needs a timeout that is a time span such as 00:00:05.");
            }

            if (authority.ForwardedIdentity is { } signing)
            {
                ValidateSigning(signing, $"authProxy.roleAuthorities {name} forwardedIdentity", problems);
            }
        }

        foreach (var duplicate in authorities.Where(authority => !string.IsNullOrWhiteSpace(authority.Name)).GroupBy(authority => authority.Name, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            problems.Add($"authProxy.roleAuthorities names '{duplicate.Key}' more than once.");
        }
    }

    static void ValidateProviderDetails(IList<AuthProxyProvider> providers, ICollection<string> problems)
    {
        foreach (var provider in providers)
        {
            if (provider.Scopes.Any(scope => string.IsNullOrWhiteSpace(scope) || scope.Any(char.IsWhiteSpace) || scope.Contains(',', StringComparison.Ordinal)))
            {
                problems.Add($"The scopes of the provider '{provider.Identity}' must each be one word without commas.");
            }

            if (provider.CredentialsSecretRef is { } credentials && (string.IsNullOrWhiteSpace(credentials.Name) || string.IsNullOrWhiteSpace(credentials.ClientIdKey) || string.IsNullOrWhiteSpace(credentials.ClientSecretKey)))
            {
                problems.Add($"The credentialsSecretRef of the provider '{provider.Identity}' needs a name, clientIdKey and clientSecretKey.");
            }
        }
    }

    static bool IsAddressOrNetwork(string value) =>
        System.Net.IPAddress.TryParse(value, out _) || System.Net.IPNetwork.TryParse(value, out _);

    static bool IsHttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps;

    static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
}
