// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Produces what AuthProxy and the application of a Performance need to sign and verify forwarded identity over HTTPS: AuthProxy signs every identity-bearing request to the application with the HMAC proof (v1, and v3 for a rehearsal), the application verifies it and accepts nothing unsigned. The shared secrets reach the containers through Secret references, the certificates as mounted files.
/// </summary>
public static class ForwardedIdentityContract
{
    /// <summary>
    /// The port the application serves HTTPS on, for AuthProxy only. Its own port keeps serving plain HTTP inside the cluster.
    /// </summary>
    public const int HttpsPort = 8443;

    /// <summary>
    /// Where the hop's certificates are mounted, in AuthProxy and in the application alike.
    /// </summary>
    public const string CertificatesDirectory = "/run/secrets/forwarded-identity";

    /// <summary>
    /// The file and Secret key of the authorities AuthProxy trusts.
    /// </summary>
    public const string TrustedAuthoritiesFile = "ca.crt";

    /// <summary>
    /// The file and Secret key of AuthProxy's client certificate.
    /// </summary>
    public const string ClientCertificateFile = "client.crt";

    /// <summary>
    /// The file and Secret key of AuthProxy's client key.
    /// </summary>
    public const string ClientKeyFile = "client.key";

    /// <summary>
    /// The file and Secret key of the application's server certificate.
    /// </summary>
    public const string ServerCertificateFile = "tls.crt";

    /// <summary>
    /// The file and Secret key of the application's server key.
    /// </summary>
    public const string ServerKeyFile = "tls.key";

    const string ServiceIdentity = "Cratis__AuthProxy__Services__application__ForwardedIdentity__";
    const string ArcIdentity = "Cratis__Arc__ForwardedIdentity__";

    /// <summary>
    /// Determines whether the hop from AuthProxy to the application can be signed: AuthProxy fronts an application the Performance runs. A gateway fronts a Service the operator does not configure, and a published Stage application trusts the addresses of its proxies instead.
    /// </summary>
    /// <param name="spec">The spec.</param>
    /// <returns>True when the hop can be signed.</returns>
    public static bool CanSign(PerformanceSpec spec) =>
        spec.AuthProxy.Enabled && !GatewayMode.IsGateway(spec) && !PublishedStageContract.IsPublished(spec);

    /// <summary>
    /// Determines whether AuthProxy signs forwarded identity to the application: when the hop can be signed and the Performance asks for it (authProxy.signForwardedIdentity), or opens rehearsal selection, polls a selection source or allows rehearsal switching, as a rehearsal reaches the application only in signed identity. Anything else keeps the plain HTTP hop.
    /// </summary>
    /// <param name="spec">The spec.</param>
    /// <returns>True when the hop is signed.</returns>
    public static bool IsSigned(PerformanceSpec spec) =>
        CanSign(spec) && (spec.AuthProxy.SignForwardedIdentity || OpensRehearsals(spec.Rehearsals));

    /// <summary>
    /// Determines whether rehearsal settings ask for anything: selection, a selection source or switching.
    /// </summary>
    /// <param name="rehearsals">The rehearsal settings.</param>
    /// <returns>True when any of them is set.</returns>
    public static bool OpensRehearsals(RehearsalsSpec rehearsals) =>
        rehearsals.Selection || rehearsals.SelectionSource is not null || rehearsals.Switching;

    /// <summary>
    /// Gets the audience AuthProxy signs for and the application verifies.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The audience.</returns>
    public static string Audience(Performance performance) =>
        $"{PerformanceNames.For(performance).Application}.{performance.Metadata.NamespaceProperty}";

    /// <summary>
    /// Gets the address AuthProxy reaches the application on.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The HTTPS base address of the application's Service.</returns>
    public static string ApplicationAddress(Performance performance) =>
        $"https://{PerformanceNames.For(performance).Application}:{HttpsPort}/";

    /// <summary>
    /// Gets the Secret key of the secret of the key AuthProxy signs with and the application verifies with first.
    /// </summary>
    /// <param name="index">The index of the key: 0 for the current one, then the ones it replaced, newest first.</param>
    /// <returns>The key in the Secret.</returns>
    public static string SecretKeyOf(int index) => $"secret-{index}";

    /// <summary>
    /// Gets the files of the Secret that holds what the two sides share.
    /// </summary>
    /// <param name="material">The forwarded identity material.</param>
    /// <param name="publicRoots">The public root certificates AuthProxy also trusts, in PEM.</param>
    /// <returns>The file contents by file name.</returns>
    public static IReadOnlyDictionary<string, string> SecretFiles(ForwardedIdentityMaterial material, string publicRoots)
    {
        var certificates = material.Certificates;
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [TrustedAuthoritiesFile] = string.Concat(new[] { certificates.Authority.CertificatePem }.Concat(certificates.PreviousAuthorities).Select(pem => pem.TrimEnd() + "\n")) + publicRoots,
            [ClientCertificateFile] = certificates.AuthProxy.CertificatePem,
            [ClientKeyFile] = certificates.AuthProxy.PrivateKeyPem,
            [ServerCertificateFile] = certificates.Application.CertificatePem,
            [ServerKeyFile] = certificates.Application.PrivateKeyPem
        };
        var keys = Keys(material);
        for (var index = 0; index < keys.Count; index++)
        {
            files[SecretKeyOf(index)] = keys[index].SecretBase64;
        }

        return files;
    }

    /// <summary>
    /// Gets the environment variables of AuthProxy that hold no secret.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="current">The key AuthProxy signs with.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, string> AuthProxyVariables(Performance performance, ForwardedIdentityKey current) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{ServiceIdentity}Audience"] = Audience(performance),
            [$"{ServiceIdentity}KeyId"] = current.KeyId,
            ["Cratis__AuthProxy__BackendTls__ClientCertificate__CertificatePath"] = $"{CertificatesDirectory}/{ClientCertificateFile}",
            ["Cratis__AuthProxy__BackendTls__ClientCertificate__KeyPath"] = $"{CertificatesDirectory}/{ClientKeyFile}",
            ["Cratis__AuthProxy__BackendTls__TrustedCertificateAuthoritiesPath"] = $"{CertificatesDirectory}/{TrustedAuthoritiesFile}"
        };

    /// <summary>
    /// Gets the environment variables of AuthProxy that Kubernetes fills from the shared Secret.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, ResolvedSecretRef> AuthProxySecretVariables(Performance performance) =>
        new Dictionary<string, ResolvedSecretRef>(StringComparer.Ordinal)
        {
            [$"{ServiceIdentity}SecretBase64"] = new(PerformanceNames.For(performance).ForwardedIdentitySecret, SecretKeyOf(0))
        };

    /// <summary>
    /// Gets the environment variables of AuthProxy that sign the tenant list when it is on the application: the tenant flow is configured apart from the service, and reuses its key.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="current">The key AuthProxy signs with.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, string> TenantListVariables(Performance performance, ForwardedIdentityKey current) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{AuthProxyContract.TenantResolution}Options__ForwardedIdentity__Audience"] = Audience(performance),
            [$"{AuthProxyContract.TenantResolution}Options__ForwardedIdentity__KeyId"] = current.KeyId
        };

    /// <summary>
    /// Gets the environment variable of AuthProxy that Kubernetes fills with the tenant list's secret.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, ResolvedSecretRef> TenantListSecretVariables(Performance performance) =>
        new Dictionary<string, ResolvedSecretRef>(StringComparer.Ordinal)
        {
            [$"{AuthProxyContract.TenantResolution}Options__ForwardedIdentity__SecretBase64"] = new(PerformanceNames.For(performance).ForwardedIdentitySecret, SecretKeyOf(0))
        };

    /// <summary>
    /// Gets the environment variables of the application that hold no secret: its two listeners and the verifier.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The forwarded identity material.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, string> ApplicationVariables(Performance performance, ForwardedIdentityMaterial material)
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Naming endpoints replaces the default listener, so the plain one is named as well.
            ["Kestrel__Endpoints__Http__Url"] = $"http://+:{performance.Spec.Application.Port}",
            ["Kestrel__Endpoints__Https__Url"] = $"https://+:{HttpsPort}",
            ["Kestrel__Endpoints__Https__Certificate__Path"] = $"{CertificatesDirectory}/{ServerCertificateFile}",
            ["Kestrel__Endpoints__Https__Certificate__KeyPath"] = $"{CertificatesDirectory}/{ServerKeyFile}",
            ["Cratis__Arc__TrustForwardedIdentityHeaders"] = "true",
            [$"{ArcIdentity}Enabled"] = "true",
            [$"{ArcIdentity}Audience"] = Audience(performance)
        };
        var keys = Keys(material);
        for (var index = 0; index < keys.Count; index++)
        {
            variables[$"{ArcIdentity}Keys__{index}__KeyId"] = keys[index].KeyId;
        }

        return variables;
    }

    /// <summary>
    /// Gets the environment variables of the application that Kubernetes fills from the shared Secret: the secret of every key it accepts.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="material">The forwarded identity material.</param>
    /// <returns>The variables by name.</returns>
    public static IReadOnlyDictionary<string, ResolvedSecretRef> ApplicationSecretVariables(Performance performance, ForwardedIdentityMaterial material)
    {
        var secret = PerformanceNames.For(performance).ForwardedIdentitySecret;
        var keys = Keys(material);
        return Enumerable.Range(0, keys.Count).ToDictionary(index => $"{ArcIdentity}Keys__{index}__SecretBase64", index => new ResolvedSecretRef(secret, SecretKeyOf(index)), StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the files of the shared Secret AuthProxy mounts.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The mount.</returns>
    public static SecretMount AuthProxyMount(Performance performance) =>
        Mount(performance, TrustedAuthoritiesFile, ClientCertificateFile, ClientKeyFile);

    /// <summary>
    /// Gets the files of the shared Secret the application mounts.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The mount.</returns>
    public static SecretMount ApplicationMount(Performance performance) =>
        Mount(performance, ServerCertificateFile, ServerKeyFile);

    /// <summary>
    /// Gets what of the shared Secret a workload uses, by name, so the workload rolls when it changes.
    /// </summary>
    /// <param name="files">The files of the shared Secret.</param>
    /// <param name="keys">The keys the workload uses.</param>
    /// <returns>The files the workload uses.</returns>
    public static IReadOnlyDictionary<string, string> Used(IReadOnlyDictionary<string, string> files, IEnumerable<string> keys) =>
        keys.Where(files.ContainsKey).ToDictionary(key => $"forwarded-identity/{key}", key => files[key], StringComparer.Ordinal);

    static SecretMount Mount(Performance performance, params string[] files) =>
        new("forwarded-identity", CertificatesDirectory, [new(PerformanceNames.For(performance).ForwardedIdentitySecret, files.ToDictionary(file => file, file => file, StringComparer.Ordinal))]);

    static List<ForwardedIdentityKey> Keys(ForwardedIdentityMaterial material) => [material.Current, .. material.Previous];
}
