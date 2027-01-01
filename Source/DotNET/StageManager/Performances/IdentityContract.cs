// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Produces what the per-application Cratis Identity of a Performance, its AuthProxy and its Ante need of each other, from the Performance alone:
/// nobody writes the service's settings by hand. AuthProxy asks the service for the roles of the person who signed in, over HTTPS and signed;
/// the service answers for the application's product, receives what the product's operator decides, and reaches the application's Ante lobby.
/// </summary>
public static class IdentityContract
{
    /// <summary>
    /// The port the service answers AuthProxy on, over HTTPS. Its plain port serves its health route inside the cluster.
    /// </summary>
    public const int HttpsPort = 8443;

    /// <summary>
    /// The port the service listens on for its health route.
    /// </summary>
    public const int Port = 8080;

    /// <summary>
    /// Where the service's certificate is mounted in it, and the authorities AuthProxy trusts in AuthProxy.
    /// </summary>
    public const string CertificatesDirectory = "/run/secrets/identity";

    /// <summary>
    /// The position of the key the tenants are asked for with: the one after the current key.
    /// </summary>
    public const int TenantsKeyIndex = 1;

    /// <summary>
    /// The file and Secret key of the authorities AuthProxy trusts.
    /// </summary>
    public const string TrustedAuthoritiesFile = "ca.crt";

    /// <summary>
    /// The file and Secret key of the service's server certificate.
    /// </summary>
    public const string ServerCertificateFile = "tls.crt";

    /// <summary>
    /// The file and Secret key of the service's server key.
    /// </summary>
    public const string ServerKeyFile = "tls.key";

    /// <summary>
    /// The name of the role authority in AuthProxy, and of the product in the service.
    /// </summary>
    public const string Name = "identity";

    /// <summary>
    /// The path the service answers its health route on.
    /// </summary>
    public const string ReadinessPath = "/healthz";

    const string Arc = "Cratis__Arc__ForwardedIdentity__";
    const string Product = $"Identity__AccessControl__Products__{Name}__";
    const string Lobby = "Identity__AccessControl__Ante__Lobbies__0__";

    /// <summary>
    /// Gets the audience AuthProxy signs its calls to the service for.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The audience.</returns>
    public static string Audience(Performance performance) =>
        $"{PerformanceNames.For(performance).Identity}.{performance.Metadata.NamespaceProperty}";

    /// <summary>
    /// Gets the event store the service keeps its own work in.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The name of the event store.</returns>
    public static string EventStoreOf(Performance performance) =>
        string.IsNullOrWhiteSpace(performance.Spec.Identity.EventStore) ? $"identity-{performance.Metadata.Name}" : performance.Spec.Identity.EventStore;

    /// <summary>
    /// Gets the audience the service makes its requests to the lobby from, and that the lobby answers it under.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The audience.</returns>
    public static string HostAudienceOf(Performance performance) => $"{performance.Metadata.Name}.identity";

    /// <summary>
    /// Gets the address of the role authority AuthProxy asks.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The address.</returns>
    public static string RoleAuthorityAddress(Performance performance) =>
        $"https://{PerformanceNames.For(performance).Identity}:{HttpsPort}/.cratis/access/{ProductOf(performance):D}/me";

    /// <summary>
    /// Gets the address AuthProxy asks for the tenants the person who signed in may enter.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The address.</returns>
    public static string TenantsAddress(Performance performance) =>
        $"https://{PerformanceNames.For(performance).Identity}:{HttpsPort}/.cratis/access/{ProductOf(performance):D}/tenants";

    /// <summary>
    /// Gets what makes the service the source of the tenants a person may enter.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The material.</param>
    /// <param name="prefix">The prefix of AuthProxy's tenant resolution.</param>
    /// <returns>The environment variables of AuthProxy.</returns>
    public static IReadOnlyDictionary<string, string> TenantListVariables(Performance performance, IdentityMaterial material, string prefix) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{prefix}Strategy"] = "Selection",
            [$"{prefix}Options__TenantsEndpoint"] = TenantsAddress(performance),
            [$"{prefix}Options__ForwardedIdentity__KeyId"] = (material.Tenants ?? material.Current).KeyId,
            [$"{prefix}Options__ForwardedIdentity__Audience"] = Audience(performance)
        };

    /// <summary>
    /// Gets the key AuthProxy signs its calls for the tenants with, as the Secret key it is read from.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="prefix">The prefix of AuthProxy's tenant resolution.</param>
    /// <returns>The variable and where it is read from.</returns>
    public static KeyValuePair<string, ResolvedSecretRef> TenantListSecret(Performance performance, string prefix) =>
        new($"{prefix}Options__ForwardedIdentity__SecretBase64", new(PerformanceNames.For(performance).IdentitySecret, SecretKeyOf(TenantsKeyIndex)));

    /// <summary>
    /// Gets the key of the Secret a signing key is kept under.
    /// </summary>
    /// <param name="index">The position of the key, 0 being the current one.</param>
    /// <returns>The key.</returns>
    public static string SecretKeyOf(int index) => $"secret-{index}";

    /// <summary>
    /// Gets the files of the Secret the service and AuthProxy share.
    /// </summary>
    /// <param name="material">The material.</param>
    /// <param name="publicRoots">The public roots AuthProxy keeps trusting, as PEM.</param>
    /// <returns>The files.</returns>
    public static IReadOnlyDictionary<string, string> SecretFiles(IdentityMaterial material, string publicRoots)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [TrustedAuthoritiesFile] = Authorities(material) + publicRoots,
            [ServerCertificateFile] = material.Server.CertificatePem,
            [ServerKeyFile] = material.Server.PrivateKeyPem
        };
        var keys = Keys(material);
        for (var index = 0; index < keys.Count; index++)
        {
            files[SecretKeyOf(index)] = keys[index].SecretBase64;
        }

        return files;
    }

    /// <summary>
    /// Gets the authorities of the service, as PEM, for a trust file that already holds others.
    /// </summary>
    /// <param name="material">The material.</param>
    /// <returns>The authority that issues now and the ones it replaced.</returns>
    public static string Authorities(IdentityMaterial material) =>
        string.Concat(new[] { material.Authority.CertificatePem }.Concat(material.PreviousAuthorities).Select(pem => pem.TrimEnd() + "\n"));

    /// <summary>
    /// Gets the settings of the service that hold no secret.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The material.</param>
    /// <returns>The environment variables.</returns>
    public static IReadOnlyDictionary<string, string> EnvironmentVariables(Performance performance, IdentityMaterial material)
    {
        var spec = performance.Spec;
        var identity = spec.Identity;
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Production",

            // Naming endpoints replaces the default listener, so the plain one is named as well.
            ["Kestrel__Endpoints__Http__Url"] = $"http://+:{Port}",
            ["Kestrel__Endpoints__Https__Url"] = $"https://+:{HttpsPort}",
            ["Kestrel__Endpoints__Https__Certificate__Path"] = $"{CertificatesDirectory}/{ServerCertificateFile}",
            ["Kestrel__Endpoints__Https__Certificate__KeyPath"] = $"{CertificatesDirectory}/{ServerKeyFile}",
            ["Identity__Application__EventStore"] = EventStoreOf(performance),
            ["Identity__Application__NamingPolicy"] = "camelCase",
            [$"{Product}Product"] = ProductOf(performance).ToString("D"),
            [$"{Product}EventStore"] = spec.Application.EventStores[0],
            ["Cratis__Arc__TrustForwardedIdentityHeaders"] = "true",
            [$"{Arc}Enabled"] = "true",
            [$"{Arc}Audience"] = Audience(performance)
        };
        AddList(variables, $"{Product}OperatorStores", identity.OperatorStores);
        AddList(variables, "Identity__AccessControl__Operators", identity.Operators);
        if (!string.IsNullOrWhiteSpace(identity.DeclarationEnvironment))
        {
            variables[$"{Product}Environment"] = identity.DeclarationEnvironment;
        }

        if (!string.IsNullOrWhiteSpace(identity.OwnerTenant))
        {
            variables[$"{Product}OwnerTenant"] = identity.OwnerTenant;
        }

        for (var index = 0; index < identity.InitialAccess.Count; index++)
        {
            var access = identity.InitialAccess[index];
            variables[$"{Product}InitialAccess__{index}__Tenant"] = access.Tenant;
            variables[$"{Product}InitialAccess__{index}__IdentityProvider"] = access.IdentityProvider;
            variables[$"{Product}InitialAccess__{index}__Subject"] = access.Subject;
            variables[$"{Product}InitialAccess__{index}__Role"] = access.Role;
        }

        var keys = Keys(material);
        for (var index = 0; index < keys.Count; index++)
        {
            variables[$"{Arc}Keys__{index}__KeyId"] = keys[index].KeyId;
        }

        // The application's own Ante: the people who accept an invitation become members, and invitations are made through it.
        if (spec.Onboarding.Enabled)
        {
            variables[$"{Lobby}Product"] = ProductOf(performance).ToString("D");
            variables[$"{Lobby}Store"] = OnboardingIdentity.For(performance).EventStore;
            variables[$"{Lobby}LobbyAudience"] = OnboardingIdentity.LobbyAudienceOf(performance);
            variables[$"{Lobby}HostAudience"] = HostAudienceOf(performance);
        }

        return variables;
    }

    /// <summary>
    /// Gets the settings of the service that are secrets, with the Secret key each is read from.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The material.</param>
    /// <param name="connection">Where the Chronicle connection string of the Performance is kept.</param>
    /// <returns>The variables.</returns>
    public static IReadOnlyDictionary<string, ResolvedSecretRef> SecretVariables(Performance performance, IdentityMaterial material, ChronicleConnectionRef connection)
    {
        var secret = PerformanceNames.For(performance).IdentitySecret;
        var variables = new Dictionary<string, ResolvedSecretRef>(StringComparer.Ordinal)
        {
            ["Cratis__Chronicle__ConnectionString"] = new(connection.SecretName, connection.Key)
        };
        var keys = Keys(material);
        for (var index = 0; index < keys.Count; index++)
        {
            variables[$"{Arc}Keys__{index}__SecretBase64"] = new(secret, SecretKeyOf(index));
        }

        return variables;
    }

    /// <summary>
    /// Gets the mount of the service's certificate in the service.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The mount.</returns>
    public static SecretMount ServiceMount(Performance performance) => Mount(performance, ServerCertificateFile, ServerKeyFile);

    /// <summary>
    /// Gets the mount of the authorities AuthProxy trusts, for an AuthProxy that has no signed hop to the application to carry them.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The mount.</returns>
    public static SecretMount AuthProxyMount(Performance performance) => Mount(performance, TrustedAuthoritiesFile);

    /// <summary>
    /// Gets what makes the service a role authority of AuthProxy, after the ones the Performance names itself.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The material.</param>
    /// <param name="prefix">The prefix of AuthProxy's role authorities of the application.</param>
    /// <returns>The environment variables of AuthProxy.</returns>
    public static IReadOnlyDictionary<string, string> RoleAuthorityVariables(Performance performance, IdentityMaterial material, string prefix)
    {
        var authority = $"{prefix}{performance.Spec.AuthProxy.RoleAuthorities.Count}__";
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{authority}Name"] = Name,
            [$"{authority}Url"] = RoleAuthorityAddress(performance),
            [$"{authority}ForwardedIdentity__KeyId"] = material.Current.KeyId,
            [$"{authority}ForwardedIdentity__Audience"] = Audience(performance)
        };
    }

    /// <summary>
    /// Gets the key AuthProxy signs its calls to the service with, as the Secret key it is read from.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="prefix">The prefix of AuthProxy's role authorities of the application.</param>
    /// <returns>The variable and where it is read from.</returns>
    public static KeyValuePair<string, ResolvedSecretRef> RoleAuthoritySecret(Performance performance, string prefix) =>
        new($"{prefix}{performance.Spec.AuthProxy.RoleAuthorities.Count}__ForwardedIdentity__SecretBase64", new(PerformanceNames.For(performance).IdentitySecret, SecretKeyOf(0)));

    /// <summary>
    /// Gets the files of the shared Secret a workload uses, so that a change to one of them rolls that workload and no other.
    /// </summary>
    /// <param name="files">The files of the shared Secret.</param>
    /// <param name="keys">The keys the workload uses.</param>
    /// <returns>The files, named apart from the workload's own.</returns>
    public static IReadOnlyDictionary<string, string> Used(IReadOnlyDictionary<string, string> files, IEnumerable<string> keys) =>
        keys.Where(files.ContainsKey).ToDictionary(key => $"identity/{key}", key => files[key], StringComparer.Ordinal);

    /// <summary>
    /// Gets the id of the product.
    /// </summary>
    /// <param name="performance">The Performance, whose spec is valid.</param>
    /// <returns>The id.</returns>
    public static Guid ProductOf(Performance performance) => Guid.Parse(performance.Spec.Identity.Product);

    static SecretMount Mount(Performance performance, params string[] files) =>
        new("identity", CertificatesDirectory, [new(PerformanceNames.For(performance).IdentitySecret, files.ToDictionary(file => file, file => file, StringComparer.Ordinal))]);

    static List<ForwardedIdentityKey> Keys(IdentityMaterial material) => [material.Current, .. material.Tenants is null ? [] : new[] { material.Tenants }, .. material.Previous];

    static void AddList(Dictionary<string, string> variables, string name, IList<string> values)
    {
        for (var index = 0; index < values.Count; index++)
        {
            variables[$"{name}__{index}"] = values[index];
        }
    }
}
