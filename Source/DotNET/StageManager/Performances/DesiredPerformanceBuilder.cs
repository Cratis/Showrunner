// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Builds the desired state of a Performance from its spec, the resolved environment, the Chronicle connection and the signing keys. It is a pure function: nothing is read from or written to the cluster here.
/// </summary>
public static class DesiredPerformanceBuilder
{
    const string ApplicationSecretsDirectory = "/run/secrets/cratis";
    const string TrustedAuthoritiesDirectory = "/run/secrets/trusted-authorities";

    /// <summary>Tells whether AuthProxy keeps each browser on one replica of the application.</summary>
    /// <param name="performance">The Performance.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool StickyRoutingRuns(Performance performance) =>
        performance.Spec.AuthProxy is { Enabled: true, StickyRouting: true, Upstream: null };

    /// <summary>
    /// Builds the desired state.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="connection">The Chronicle connection Secret to mount.</param>
    /// <param name="environment">The resolved Cratis environment.</param>
    /// <param name="keys">The generated signing keys.</param>
    /// <param name="published">What a published Stage application needs, null for any other application.</param>
    /// <param name="readSide">The read side of the named sinks and the graph of the Production, or null for none.</param>
    /// <returns>The desired state.</returns>
    /// <exception cref="InvalidOperationException">The hop is signed but the signing keys hold no forwarded identity material.</exception>
    public static DesiredPerformance Build(Performance performance, ChronicleConnectionRef? connection, ResolvedEnvironment environment, SigningKeyState keys, PublishedInputs? published = null, ApplicationReadSide? readSide = null)
    {
        var spec = performance.Spec;
        var names = PerformanceNames.For(performance);
        var revisionKey = keys.Invitation.Current.PrivateKeyPem;
        var secrets = new List<V1Secret>();
        var workloads = new List<WorkloadDefinition>();

        var applicationFiles = environment.Values
            .Where(pair => EnvironmentKeys.IsForApplication(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        // What the application's secret settings hold is not a file of its own, but a change of it has to roll the pods.
        var applicationRevisionFiles = With(applicationFiles, environment.Values.Where(pair => pair.Key.StartsWith(EnvironmentKeys.ApplicationSecretPrefix, StringComparison.Ordinal)).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));

        // What AuthProxy and the Performance's own Cratis Identity share: the key its calls are signed with and the certificate it answers with.
        IdentityShared? identity = null;
        if (spec.Identity.Enabled)
        {
            var material = keys.Identity ?? throw new InvalidOperationException($"The signing keys of '{names.Performance}' hold no material for its Cratis Identity.");
            identity = new(material, IdentityContract.SecretFiles(material, SystemTrust.Roots));
            secrets.Add(SecretFactory.Create(performance, names.IdentitySecret, IdentityContract.Name, identity.Files));
        }

        // What AuthProxy and the application share to sign and verify forwarded identity over HTTPS. The signed hop comes with rehearsals.
        SharedMaterial? shared = null;
        if (ForwardedIdentityContract.IsSigned(spec))
        {
            var material = keys.ForwardedIdentity ?? throw new InvalidOperationException($"The signing keys of '{names.Performance}' hold no forwarded identity material, which a signed hop needs.");

            // AuthProxy has one file of authorities it trusts: with a Cratis Identity of its own, that file names the service's authority too.
            shared = new(material, ForwardedIdentityContract.SecretFiles(material, (identity is null ? string.Empty : IdentityContract.Authorities(identity.Material)) + SystemTrust.Roots));
            secrets.Add(SecretFactory.Create(performance, names.ForwardedIdentitySecret, "forwarded-identity", shared.Files));
        }

        // A gateway fronts a Service that already exists: there is no application to run or to hand values to.
        if (!GatewayMode.IsGateway(spec))
        {
            secrets.Add(SecretFactory.Create(performance, names.ApplicationSecret, "application", applicationFiles));
            workloads.Add(published is null
                ? Application(performance, names, connection!, readSide ?? ApplicationReadSide.None, applicationRevisionFiles, revisionKey, shared)
                : PublishedApplication(performance, names, published, applicationFiles, revisionKey));
        }

        if (spec.AuthProxy.Enabled)
        {
            var files = AuthProxyContract.SecretFiles(performance, environment, keys);
            secrets.Add(SecretFactory.Create(performance, names.AuthProxySecret, "authproxy", files));
            workloads.Add(AuthProxy(performance, names, files, revisionKey, shared, identity));
        }

        if (spec.Onboarding.Enabled)
        {
            var files = AnteContract.SecretFiles(performance, environment, keys);
            secrets.Add(SecretFactory.Create(performance, names.AnteSecret, "ante", files));
            workloads.Add(Ante(performance, names, connection!, files, revisionKey));
        }

        if (identity is not null)
        {
            workloads.Add(Identity(performance, names, connection!, identity, revisionKey));
        }

        return new(
            secrets,
            [.. workloads.Select(workload => WorkloadFactory.Deployment(performance, workload))],
            [.. workloads.Select(workload => WorkloadFactory.Service(performance, workload)), .. ReplicaServices(performance, names, workloads)],
            spec.Ingress.Enabled ? IngressFactory.Create(performance) : null,
            published is null ? null : PublishedNetworkPolicy.Create(performance),
            GatewayMode.IsGateway(spec) ? null : ApplicationEgressPolicy.Create(performance),
            AuthProxyEgressPolicy.Create(performance));
    }

    /// <summary>The headless Service of the application's replicas, when AuthProxy keeps each browser on one of them.</summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="names">Its names.</param>
    /// <param name="workloads">The workloads it runs.</param>
    /// <returns>The Service, or none.</returns>
    static IEnumerable<V1Service> ReplicaServices(Performance performance, PerformanceNames names, IEnumerable<WorkloadDefinition> workloads) =>
        StickyRoutingRuns(performance)
            ? workloads.Where(workload => workload.Name == names.Application).Select(workload => WorkloadFactory.ReplicaService(performance, workload, names.ApplicationReplicas))
            : [];

    /// <summary>The connection string, and when the Secret holds the authority that issued Chronicle's certificate, that too, so the workload can validate the server.</summary>
    /// <param name="connection">The connection Secret.</param>
    /// <returns>The source of the files the mounted folder gets from it.</returns>
    static SecretSource ConnectionSource(ChronicleConnectionRef connection)
    {
        var items = new Dictionary<string, string> { [connection.Key] = ChronicleConnectionRef.FileName };
        if (connection.HasAuthority)
        {
            items[ChronicleConnectionRef.AuthorityKey] = ChronicleConnectionRef.AuthorityFileName;
        }

        return new(connection.SecretName, items);
    }

    static WorkloadDefinition Application(Performance performance, PerformanceNames names, ChronicleConnectionRef connection, ApplicationReadSide readSide, IReadOnlyDictionary<string, string> files, string revisionKey, SharedMaterial? shared)
    {
        var spec = performance.Spec;
        Dictionary<string, string> variables = new(spec.Application.Settings, StringComparer.Ordinal)
        {
            ["CRATIS_SECRETS_DIRECTORY"] = ApplicationSecretsDirectory,
            ["CRATIS_CHRONICLE_CONNECTION_STRING_FILE"] = $"{ApplicationSecretsDirectory}/{ChronicleConnectionRef.FileName}"
        };
        Merge(variables, connection.Validation(ApplicationSecretsDirectory));
        if (!string.IsNullOrWhiteSpace(spec.Environment.Name))
        {
            variables["CRATIS_ENVIRONMENT"] = spec.Environment.Name;
        }

        if (spec.Rehearsals.Switching)
        {
            variables["Cratis__Arc__Switching__AllowRehearsalSwitching"] = "true";
        }

        // The application tags the invitations it hands Ante with the audience Ante answers to.
        if (spec.Onboarding.Enabled)
        {
            variables["Ante__Audience"] = OnboardingIdentity.LobbyAudienceOf(performance);
        }

        foreach (var (name, value) in readSide.EnvironmentVariables)
        {
            variables[name] = value;
        }

        List<SecretMount> secretMounts = [new("environment", ApplicationSecretsDirectory, [new(names.ApplicationSecret), ConnectionSource(connection)])];
        if (readSide.Mount is { } sinks)
        {
            secretMounts.Add(sinks);
        }

        var secretVariables = new Dictionary<string, ResolvedSecretRef>(readSide.SecretEnvironmentVariables, StringComparer.Ordinal);
        foreach (var secret in spec.Application.Secrets)
        {
            secretVariables[secret.Name] = new(secret.SecretRef.Name, secret.SecretRef.Key!);
        }

        if (spec.Application.TrustedAuthorities.Count > 0)
        {
            secretMounts.Add(new(
                "trusted-authorities",
                TrustedAuthoritiesDirectory,
                [.. spec.Application.TrustedAuthorities
                    .GroupBy(authority => authority.Name, StringComparer.Ordinal)
                    .Select(group => new SecretSource(group.Key, group.ToDictionary(authority => authority.Key!, authority => $"{group.Key}-{authority.Key}.crt", StringComparer.Ordinal)))]));

            // .NET reads every file of every folder named here, so the authorities are trusted beside the public ones and not instead of them.
            variables["SSL_CERT_DIR"] = $"/etc/ssl/certs:{TrustedAuthoritiesDirectory}";
        }
        var revisionFiles = files;
        if (shared is not null)
        {
            var keys = ForwardedIdentityContract.ApplicationSecretVariables(performance, shared.Material);
            Merge(variables, ForwardedIdentityContract.ApplicationVariables(performance, shared.Material));
            Merge(secretVariables, keys);
            secretMounts.Add(ForwardedIdentityContract.ApplicationMount(performance));
            revisionFiles = With(files, ForwardedIdentityContract.Used(shared.Files, [ForwardedIdentityContract.ServerCertificateFile, .. keys.Values.Select(reference => reference.Key)]));
        }

        return new(
            names.Application,
            "application",
            spec.Application.Image,
            spec.Application.Port,
            spec.Application.Replicas,
            variables,
            secretMounts,
            [],
            ConfigRevision.Of(revisionKey, revisionFiles),
            ApplicationPod.Resources(spec.Application),
            string.IsNullOrWhiteSpace(spec.Application.Probes.ReadinessPath) ? null : spec.Application.Probes.ReadinessPath,
            string.Equals(spec.Application.Strategy, ApplicationSpec.RollingUpdate, StringComparison.Ordinal),
            string.Equals(spec.Application.Strategy, ApplicationSpec.Recreate, StringComparison.Ordinal),
            secretVariables,
            ApplicationPod.Shape(spec.Application),
            shared is null ? null : ForwardedIdentityContract.HttpsPort);
    }

    static Dictionary<string, string> Merged(IReadOnlyDictionary<string, string> first, IReadOnlyDictionary<string, string> second)
    {
        Dictionary<string, string> merged = new(first, StringComparer.Ordinal);
        Merge(merged, second);
        return merged;
    }

    static void Merge<TValue>(Dictionary<string, TValue> target, IReadOnlyDictionary<string, TValue> source)
    {
        foreach (var (name, value) in source)
        {
            target[name] = value;
        }
    }

    static Dictionary<string, string> With(IReadOnlyDictionary<string, string> files, IReadOnlyDictionary<string, string> more)
    {
        var merged = files.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Merge(merged, more);
        return merged;
    }

    static WorkloadDefinition PublishedApplication(Performance performance, PerformanceNames names, PublishedInputs published, IReadOnlyDictionary<string, string> files, string revisionKey)
    {
        var spec = performance.Spec;
        var settings = spec.Application.Published!;
        List<SecretMount> secretMounts =
        [
            new("environment", ApplicationSecretsDirectory, [new(names.ApplicationSecret), new(published.Storage.SecretName, new Dictionary<string, string> { [published.Storage.Key] = PublishedStageContract.StorageFile })])
        ];
        if (published.NotesToken is { } token)
        {
            secretMounts.Add(new("notes", PublishedStageContract.NotesDirectory, [new(token.SecretName, new Dictionary<string, string> { [token.Key] = PublishedStageContract.NotesTokenFile })]));
        }

        return new(
            names.Application,
            "application",
            published.Release.Image,
            PublishedStageContract.Port,
            1,
            PublishedStageContract.EnvironmentVariables(performance, ApplicationSecretsDirectory),
            secretMounts,
            [new("package", PublishedStageContract.PackageDirectory, published.Release.PackageConfigMap)],
            ConfigRevision.Of(revisionKey, files),
            PublishedStageContract.Resources(settings),
            PublishedStageContract.ReadinessPath,

            // Stage runs its Chronicle kernel in-process against the application's database: two pods during a
            // rollout would be two kernels writing the same event store, so the old one stops first.
            StopBeforeRollout: true);
    }

    static WorkloadDefinition Identity(Performance performance, PerformanceNames names, ChronicleConnectionRef connection, IdentityShared identity, string revisionKey)
    {
        var secretVariables = IdentityContract.SecretVariables(performance, identity.Material, connection);

        // Exactly one Cratis Identity per Performance, so one replica: it owns its own event store.
        return new(
            names.Identity,
            IdentityContract.Name,
            performance.Spec.Identity.Image,
            IdentityContract.Port,
            1,
            IdentityContract.EnvironmentVariables(performance, identity.Material),
            [IdentityContract.ServiceMount(performance)],
            [],
            ConfigRevision.Of(revisionKey, IdentityContract.Used(identity.Files, [IdentityContract.ServerCertificateFile, .. secretVariables.Values.Select(reference => reference.Key)])),
            ApplicationPod.ResourcesOf(performance.Spec.Identity.Resources),
            IdentityContract.ReadinessPath,
            SecretEnvironment: secretVariables,
            HttpsPort: IdentityContract.HttpsPort);
    }

    static WorkloadDefinition AuthProxy(Performance performance, PerformanceNames names, IReadOnlyDictionary<string, string> files, string revisionKey, SharedMaterial? shared, IdentityShared? identity)
    {
        var proxy = performance.Spec.AuthProxy;
        var variables = AuthProxyContract.EnvironmentVariables(performance).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        var secretVariables = new Dictionary<string, ResolvedSecretRef>(AuthProxyContract.SigningSecretVariables(performance), StringComparer.Ordinal);
        List<SecretMount> secretMounts = [new("environment", AuthProxyContract.SecretsDirectory, [new(names.AuthProxySecret)])];
        var revisionFiles = files;
        if (shared is not null)
        {
            Merge(variables, ForwardedIdentityContract.AuthProxyVariables(performance, shared.Material.Current));
            Merge(secretVariables, ForwardedIdentityContract.AuthProxySecretVariables(performance));
            if (AuthProxyContract.TenantListIsOnApplication(performance))
            {
                Merge(variables, ForwardedIdentityContract.TenantListVariables(performance, shared.Material.Current));
                Merge(secretVariables, ForwardedIdentityContract.TenantListSecretVariables(performance));
            }

            if (performance.Spec.Rehearsals.SelectionSource is { } source)
            {
                secretVariables["Cratis__AuthProxy__Rehearsals__Selection__Source__Credential"] = RehearsalSelectionSourceSpec.CredentialOf(source);
            }

            secretMounts.Add(ForwardedIdentityContract.AuthProxyMount(performance));
            revisionFiles = With(files, ForwardedIdentityContract.Used(shared.Files, [ForwardedIdentityContract.TrustedAuthoritiesFile, ForwardedIdentityContract.ClientCertificateFile, ForwardedIdentityContract.SecretKeyOf(0)]));
        }

        if (identity is not null)
        {
            // The Performance's own Cratis Identity is a role authority of the application, asked over HTTPS with a signed call.
            Merge(variables, IdentityContract.RoleAuthorityVariables(performance, identity.Material, AuthProxyContract.RoleAuthorities));
            var key = IdentityContract.RoleAuthoritySecret(performance, AuthProxyContract.RoleAuthorities);
            secretVariables[key.Key] = key.Value;
            if (performance.Spec.AuthProxy.Tenancy?.FromIdentity == true)
            {
                // The same service says which tenants a person may enter, with the same signed call.
                Merge(variables, IdentityContract.TenantListVariables(performance, identity.Material, AuthProxyContract.TenantResolution));
                var tenants = IdentityContract.TenantListSecret(performance, AuthProxyContract.TenantResolution);
                secretVariables[tenants.Key] = tenants.Value;
            }

            string[] used = [IdentityContract.SecretKeyOf(0), IdentityContract.SecretKeyOf(IdentityContract.TenantsKeyIndex)];
            if (shared is null)
            {
                // No signed hop carries a file of trusted authorities, so the service's own is mounted and named.
                variables["Cratis__AuthProxy__BackendTls__TrustedCertificateAuthoritiesPath"] = $"{IdentityContract.CertificatesDirectory}/{IdentityContract.TrustedAuthoritiesFile}";
                secretMounts.Add(IdentityContract.AuthProxyMount(performance));
                used = [.. used, IdentityContract.TrustedAuthoritiesFile];
            }

            revisionFiles = With(revisionFiles, IdentityContract.Used(identity.Files, used));
        }

        List<ConfigMapMount> configMaps = [];
        if (proxy.Pages is { } pages)
        {
            configMaps.Add(new("pages", AuthProxyContract.PagesDirectory, pages.ConfigMapRef.Name));
        }

        // The key ring is one ReadWriteOnce claim: the old pod lets go of it before the new one starts.
        PodShape? shape = proxy.DataProtection is { } protection
            ? new(
                Volumes: [new() { Name = "keys", PersistentVolumeClaim = new() { ClaimName = protection.ClaimName } }],
                VolumeMounts: [new() { Name = "keys", MountPath = AuthProxyContract.KeysDirectory }])
            : null;

        return new(
            names.AuthProxy,
            "authproxy",
            proxy.Image,
            proxy.Port,
            proxy.Replicas,
            variables,
            secretMounts,
            configMaps,
            ConfigRevision.Of(revisionKey, revisionFiles),
            ApplicationPod.ResourcesOf(proxy.Resources),
            StopBeforeRollout: shape is not null,
            SecretEnvironment: secretVariables,
            Shape: shape);
    }

    static WorkloadDefinition Ante(Performance performance, PerformanceNames names, ChronicleConnectionRef connection, IReadOnlyDictionary<string, string> files, string revisionKey)
    {
        var onboarding = performance.Spec.Onboarding;
        List<ConfigMapMount> configMaps = [];
        if (onboarding.Legal is { } legal)
        {
            configMaps.Add(new("legal", AnteContract.LegalDirectory, legal.ConfigMapRef.Name));
        }

        if (onboarding.Branding?.Assets is { } assets)
        {
            configMaps.Add(new("brand", AnteBrandingAssets.MountDirectory, assets.ConfigMapRef.Name, [.. assets.Files]));
        }

        // Exactly one Ante per Performance, so one replica: it owns its own event store and its own state.
        return new(
            names.Ante,
            "ante",
            onboarding.Image,
            onboarding.Port,
            1,
            Merged(AnteContract.EnvironmentVariables(performance), connection.Validation(AnteContract.SecretsDirectory)),
            [new("secrets", AnteContract.SecretsDirectory, [new(names.AnteSecret), ConnectionSource(connection)])],
            configMaps,
            ConfigRevision.Of(revisionKey, files));
    }

    sealed record SharedMaterial(ForwardedIdentityMaterial Material, IReadOnlyDictionary<string, string> Files);

    sealed record IdentityShared(IdentityMaterial Material, IReadOnlyDictionary<string, string> Files);
}
