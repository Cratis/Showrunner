// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Gathers what a Performance needs before it may roll out, and says plainly what is missing. It changes nothing in the cluster, so a Performance that is not ready is never half applied.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="resolver">The environment resolver.</param>
[Singleton]
public class PerformancePreparation(IClusterResources cluster, IEnvironmentResolver resolver)
{
    readonly ApplicationReadSideBinding _readSides = new(cluster);

    /// <summary>
    /// Prepares the Performance.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="status">The status to record conditions in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What is needed to roll out, or null when the Performance is blocked, which is then recorded in <paramref name="status"/>.</returns>
    public async Task<PreparedPerformance?> PrepareAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var problems = SpecValidator.Validate(performance);
        var accepted = problems.Count == 0 || (problems is [SpecValidator.PersonasMissing] && WasAccepted(performance));
        status.Set("SpecValid", accepted, ReasonFor(problems, accepted), string.Join(' ', problems));
        if (!accepted)
        {
            status.Block();
            return null;
        }

        var source = await PrepareSourceAsync(performance, status, cancellationToken);
        if (source is null)
        {
            status.Block();
            return null;
        }

        var environment = GatewayMode.NeedsEnvironment(performance.Spec)
            ? await ResolveEnvironmentAsync(performance, status, cancellationToken)
            : NoEnvironment(status);
        if (environment is not null)
        {
            environment = await AddProviderCredentialsAsync(cluster, performance, environment, status, cancellationToken);
        }

        if (environment is not null)
        {
            environment = await AddApplicationSecretsAsync(cluster, performance, environment, status, cancellationToken);
        }

        if (environment is null)
        {
            status.Block();
            return null;
        }

        var missing = environment.Missing(EnvironmentKeys.RequiredBy(performance.Spec));
        RecordEnvironmentComplete(status, environment, missing);
        if (missing.Count > 0)
        {
            status.Block(missing);
            return null;
        }

        if (!await CheckRehearsalSelectionSourceAsync(performance, status, cancellationToken))
        {
            status.Block();
            return null;
        }

        return new(source.Connection, environment, source.Published?.Storage, source.Published?.NotesToken, source.ReadSide);
    }

    /// <summary>
    /// Gets whether the spec was accepted before and has not changed since. Such a Performance keeps being reconciled when a requirement is added, because the
    /// certificates between its workloads are renewed here: refusing it would leave it running until they expire.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>True when the spec is the one that was accepted.</returns>
    static bool WasAccepted(Performance performance) =>
        performance.Status.ObservedGeneration == performance.Metadata.Generation &&
        performance.Status.Conditions.Any(condition =>
            string.Equals(condition.Type, "SpecValid", StringComparison.Ordinal) && string.Equals(condition.Status, "True", StringComparison.Ordinal));

    static string ReasonFor(IReadOnlyList<string> problems, bool accepted) => (problems.Count, accepted) switch
    {
        (0, _) => "Valid",
        (_, true) => "PersonasMissing",
        _ => "InvalidSpec"
    };

    static ResolvedEnvironment NoEnvironment(PerformanceStatusBuilder status)
    {
        status.Set("EnvironmentResolved", true, "NotNeeded", "Nothing is taken from a Cratis environment.");
        return new(string.Empty, new Dictionary<string, string>(StringComparer.Ordinal));
    }

    /// <summary>
    /// Reads the client id and the client secret of every provider that names a credentials Secret and adds them to the environment, under the keys the environment would have held them.
    /// </summary>
    /// <param name="cluster">The cluster to read the Secrets from.</param>
    /// <param name="performance">The Performance.</param>
    /// <param name="environment">The resolved environment.</param>
    /// <param name="status">The status to record the outcome in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The environment with the credentials, or null when a Secret is missing, which is then recorded in <paramref name="status"/>.</returns>
    static async Task<ResolvedEnvironment?> AddProviderCredentialsAsync(IClusterResources cluster, Performance performance, ResolvedEnvironment environment, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var spec = performance.Spec.AuthProxy;
        var providers = spec.Enabled ? spec.Providers.Where(provider => provider.CredentialsSecretRef is not null).ToList() : [];
        if (providers.Count == 0)
        {
            return environment;
        }

        var @namespace = performance.Metadata.NamespaceProperty;
        var values = new Dictionary<string, string>(environment.Values, StringComparer.Ordinal);
        foreach (var provider in providers)
        {
            var reference = provider.CredentialsSecretRef!;
            var clientId = await cluster.GetSecretValueAsync(@namespace, reference.Name, reference.ClientIdKey, cancellationToken);
            var clientSecret = await cluster.GetSecretValueAsync(@namespace, reference.Name, reference.ClientSecretKey, cancellationToken);
            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                status.Set(
                    "ProviderCredentialsResolved",
                    false,
                    "ProviderCredentialsNotFound",
                    $"The Secret '{reference.Name}' of the provider '{provider.Identity}' does not exist or lacks the key '{reference.ClientIdKey}' or '{reference.ClientSecretKey}'.");
                return null;
            }

            values[$"{EnvironmentKeys.ProvidersPrefix}{provider.Identity}.clientId"] = clientId;
            values[$"{EnvironmentKeys.ProvidersPrefix}{provider.Identity}.clientSecret"] = clientSecret;
        }

        status.Set("ProviderCredentialsResolved", true, "Resolved", "The credentials Secret of every provider that names one exists.");
        return environment with { Values = values };
    }

    /// <summary>
    /// Reads the values of the Secrets the application's secret settings and trusted authorities name, to be sure they are there and to roll the pods when one changes.
    /// They are kept under keys that are not the application's own files, and are never written anywhere.
    /// </summary>
    /// <param name="cluster">The cluster to read the Secrets from.</param>
    /// <param name="performance">The Performance.</param>
    /// <param name="environment">The resolved environment.</param>
    /// <param name="status">The status to record the outcome in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The environment with the values, or null when a Secret or a key is missing, which is then recorded in <paramref name="status"/>.</returns>
    static async Task<ResolvedEnvironment?> AddApplicationSecretsAsync(IClusterResources cluster, Performance performance, ResolvedEnvironment environment, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var application = performance.Spec.Application;
        if (GatewayMode.IsGateway(performance.Spec) || application.Published is not null)
        {
            return environment;
        }

        List<(string Description, SecretKeyReference Reference)> wanted =
        [
            .. application.Secrets.Select(secret => ($"the setting '{secret.Name}'", secret.SecretRef)),
            .. application.TrustedAuthorities.Select(authority => ("a trusted authority", authority))
        ];
        if (wanted.Count == 0)
        {
            return environment;
        }

        var @namespace = performance.Metadata.NamespaceProperty;
        var values = new Dictionary<string, string>(environment.Values, StringComparer.Ordinal);
        foreach (var (description, reference) in wanted)
        {
            var value = await cluster.GetSecretValueAsync(@namespace, reference.Name, reference.Key!, cancellationToken);
            if (string.IsNullOrWhiteSpace(value))
            {
                status.Set(
                    "ApplicationSecretsResolved",
                    false,
                    "ApplicationSecretNotFound",
                    $"The Secret '{reference.Name}' that holds {description} does not exist, or has no key '{reference.Key}'.");
                return null;
            }

            values[$"{EnvironmentKeys.ApplicationSecretPrefix}{reference.Name}/{reference.Key}"] = value;
        }

        status.Set("ApplicationSecretsResolved", true, "Resolved", "Every Secret the application's settings and trusted authorities name exists.");
        return environment with { Values = values };
    }

    static void RecordEnvironmentComplete(PerformanceStatusBuilder status, ResolvedEnvironment environment, IReadOnlyList<string> missing) =>
        status.Set(
            "EnvironmentComplete",
            missing.Count == 0,
            missing.Count == 0 ? "Complete" : "MissingEnvironmentKeys",
            missing.Count == 0 ? "The environment has every key the Performance needs." : $"The environment '{environment.Name}' is missing {missing.Count} key(s): {string.Join(", ", missing)}.");

    static (string Reason, string Message) SinkOutcome(string production, IReadOnlyCollection<string> used, IReadOnlyCollection<string> missing) =>
        (used.Count, missing.Count) switch
        {
            (0, _) => ("NoSinksUsed", "The application uses no named sinks."),
            (_, 0) => ("Mapped", $"The Production '{production}' configures every sink the application uses: {string.Join(", ", used)}."),
            _ => ("MissingSinks", $"The Production '{production}' does not configure {missing.Count} sink(s) the application uses: {string.Join(", ", missing)}.")
        };

    static bool IsUsableCredential(string credential) =>
        credential.Length is >= 32 and <= 4096 && credential.All(character => character is > ' ' and <= '~');

    /// <summary>
    /// Checks that the credential of the live source of the operator lock exists and is one AuthProxy accepts, which it otherwise refuses at startup.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <param name="status">The status to record the outcome in.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True when there is no source or its credential is usable.</returns>
    async Task<bool> CheckRehearsalSelectionSourceAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        if (performance.Spec.Rehearsals.SelectionSource is not { } source)
        {
            return true;
        }

        var reference = RehearsalSelectionSourceSpec.CredentialOf(source);
        var credential = await cluster.GetSecretValueAsync(performance.Metadata.NamespaceProperty, reference.SecretName, reference.Key, cancellationToken);
        var (usable, reason, message) = credential switch
        {
            null => (false, "SecretNotFound", $"The credential Secret '{reference.SecretName}' of the rehearsal selection source does not exist or has no key '{reference.Key}'."),
            _ when !IsUsableCredential(credential) => (false, "CredentialNotUsable", $"The credential in the Secret '{reference.SecretName}' under '{reference.Key}' must be 32 to 4096 visible ASCII characters."),
            _ => (true, "Resolved", $"Using the credential Secret '{reference.SecretName}' for the rehearsal selection source.")
        };
        status.Set("RehearsalSelectionSource", usable, reason, message);
        return usable;
    }

    async Task<PreparationSource?> PrepareSourceAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        // A gateway runs AuthProxy only: it has no Chronicle to connect to.
        if (GatewayMode.IsGateway(performance.Spec))
        {
            return new PreparationSource(null, null, null);
        }

        return PublishedStageContract.IsPublished(performance.Spec)
            ? await PreparePublishedAsync(performance, status, cancellationToken)
            : await PrepareChronicleAsync(performance, status, cancellationToken);
    }

    async Task<PreparationSource?> PreparePublishedAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var published = await ResolvePublishedAsync(performance, status, cancellationToken);
        return published is null ? null : new(null, published, null);
    }

    async Task<PreparationSource?> PrepareChronicleAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var connection = await ResolveConnectionAsync(performance, status, cancellationToken);
        var sinks = connection is null ? SinkCheck.Failed : await CheckSinksAsync(performance, status, cancellationToken);
        var readSide = sinks.Production is { } production ? await _readSides.BindAsync(performance, production, status, cancellationToken) : ApplicationReadSide.None;
        return connection is null || !sinks.Mapped || readSide is null ? null : new(connection, null, readSide);
    }

    async Task<ChronicleConnectionRef?> ResolveConnectionAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var @namespace = performance.Metadata.NamespaceProperty;
        ChronicleConnectionRef? connection = null;
        var failure = string.Empty;

        if (performance.Spec.Chronicle is { } explicitConnection)
        {
            var reference = explicitConnection.ConnectionSecretRef;
            connection = new(reference.Name, string.IsNullOrEmpty(reference.Key) ? ChronicleConnectionRef.DefaultKey : reference.Key);
        }
        else if (performance.Spec.ProductionRef is { } production)
        {
            var secret = await cluster.GetProductionConnectionSecretNameAsync(production.Namespace ?? @namespace, production.Name, cancellationToken);
            if (secret is null)
            {
                failure = $"The Production '{production.Name}' does not exist or reports no connection Secret yet.";
            }
            else
            {
                connection = new(secret, ChronicleConnectionRef.DefaultKey);
            }
        }

        if (connection is not null && await cluster.GetSecretValueAsync(@namespace, connection.SecretName, connection.Key, cancellationToken) is null)
        {
            failure = $"The connection Secret '{connection.SecretName}' has no key '{connection.Key}'.";
            connection = null;
        }

        // The operator keeps the authority that issued Chronicle's certificate in the same Secret; a workload given it validates the server instead of accepting any certificate.
        if (connection is not null && await cluster.GetSecretValueAsync(@namespace, connection.SecretName, ChronicleConnectionRef.AuthorityKey, cancellationToken) is not null)
        {
            connection = connection with { HasAuthority = true };
        }

        status.Set("ChronicleConnection", connection is not null, connection is not null ? "Resolved" : "ChronicleNotAvailable", connection is not null ? $"Using the connection Secret '{connection.SecretName}'." : failure);
        return connection;
    }

    async Task<SinkCheck> CheckSinksAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        if (performance.Spec.ProductionRef is not { } reference)
        {
            return SinkCheck.WithoutProduction;
        }

        var used = ApplicationSinks.UsedBy(performance.Spec.Application);
        var production = await cluster.GetProductionSpecAsync(reference.Namespace ?? performance.Metadata.NamespaceProperty, reference.Name, cancellationToken);
        if (production is null)
        {
            status.Set("SinksMapped", false, "ProductionNotFound", $"The Production '{reference.Name}' does not exist, so its sinks cannot be checked.");
            return SinkCheck.Failed;
        }

        var missing = ApplicationSinks.MissingFrom(used, production);
        var (reason, message) = SinkOutcome(reference.Name, used, missing);
        status.Set("SinksMapped", missing.Count == 0, reason, message);
        return missing.Count == 0 ? new(true, production) : SinkCheck.Failed;
    }

    async Task<ResolvedEnvironment?> ResolveEnvironmentAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var @namespace = performance.Metadata.NamespaceProperty;
        var spec = performance.Spec.Environment;
        var key = string.IsNullOrEmpty(spec.ConfigMapRef.Key) ? $"{spec.Name}.yaml" : spec.ConfigMapRef.Key;
        var file = await cluster.GetConfigMapValueAsync(@namespace, spec.ConfigMapRef.Name, key, cancellationToken);
        if (file is null)
        {
            status.Set("EnvironmentResolved", false, "EnvironmentFileNotFound", $"The ConfigMap '{spec.ConfigMapRef.Name}' has no key '{key}'.");
            return null;
        }

        string? passphrase = null;
        if (spec.PassphraseSecretRef is { } reference)
        {
            passphrase = await cluster.GetSecretValueAsync(@namespace, reference.Name, string.IsNullOrEmpty(reference.Key) ? "passphrase" : reference.Key, cancellationToken);
            if (passphrase is null)
            {
                status.Set("EnvironmentResolved", false, "PassphraseNotFound", $"The passphrase Secret '{reference.Name}' does not exist or has no such key.");
                return null;
            }
        }

        return await ResolveWithAsync(spec.Name, file, passphrase, status, cancellationToken);
    }

    async Task<ResolvedEnvironment?> ResolveWithAsync(string name, string file, string? passphrase, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var resolution = await resolver.ResolveAsync(name, file, passphrase, cancellationToken);
        status.Set("EnvironmentResolved", resolution.Environment is not null, resolution.Environment is not null ? "Resolved" : "EnvironmentNotResolved", resolution.Environment is not null ? $"Resolved the environment '{name}'." : resolution.Failure);
        return resolution.Environment;
    }

    async Task<PublishedSecrets?> ResolvePublishedAsync(Performance performance, PerformanceStatusBuilder status, CancellationToken cancellationToken)
    {
        var @namespace = performance.Metadata.NamespaceProperty;
        var published = performance.Spec.Application.Published!;

        var key = PublishedStageContract.PackageKey(published);
        var package = await cluster.GetPackageStateAsync(@namespace, published.PackageConfigMapRef.Name, key, cancellationToken);
        var (packageReason, packageMessage) = package switch
        {
            null => ("PackageNotFound", $"The package ConfigMap '{published.PackageConfigMapRef.Name}' does not exist."),
            { HasKey: false } => ("PackageKeyNotFound", $"The package ConfigMap '{published.PackageConfigMapRef.Name}' has no key '{key}'."),
            { Immutable: false } => ("PackageNotImmutable", $"The package ConfigMap '{published.PackageConfigMapRef.Name}' is not immutable: a version must never change in place."),
            _ => ("PackageAvailable", $"Using the package in the ConfigMap '{published.PackageConfigMapRef.Name}'.")
        };
        var packageFound = packageReason == "PackageAvailable";
        status.Set("PackageAvailable", packageFound, packageReason, packageMessage);

        var storage = await ResolveSecretAsync(status, "StorageConnection", new(@namespace, published.StorageConnectionSecretRef, ChronicleConnectionRef.DefaultKey, "storage connection Secret"), cancellationToken);

        ResolvedSecretRef? notesToken = null;
        var notesFound = true;
        if (published.Notes is { Enabled: true } notes)
        {
            notesToken = await ResolveSecretAsync(status, "NotesCollectorToken", new(@namespace, notes.CollectorTokenSecretRef, PublishedStageContract.NotesTokenFile, "Notes collector token Secret"), cancellationToken);
            notesFound = notesToken is not null;
        }

        return packageFound && storage is not null && notesFound ? new(storage, notesToken) : null;
    }

    async Task<ResolvedSecretRef?> ResolveSecretAsync(PerformanceStatusBuilder status, string condition, SecretRequest request, CancellationToken cancellationToken)
    {
        var (@namespace, reference, defaultKey, description) = request;
        var key = string.IsNullOrEmpty(reference.Key) ? defaultKey : reference.Key;
        var found = await cluster.GetSecretValueAsync(@namespace, reference.Name, key, cancellationToken) is not null;
        status.Set(condition, found, found ? "Resolved" : "SecretNotFound", found ? $"Using the {description} '{reference.Name}'." : $"The {description} '{reference.Name}' does not exist or has no key '{key}'.");
        return found ? new(reference.Name, key) : null;
    }

    sealed record SinkCheck(bool Mapped, ProductionSpec? Production)
    {
        public static SinkCheck Failed { get; } = new(false, null);

        public static SinkCheck WithoutProduction { get; } = new(true, null);
    }

    sealed record SecretRequest(string Namespace, SecretKeyReference Reference, string DefaultKey, string Description);

    sealed record PreparationSource(ChronicleConnectionRef? Connection, PublishedSecrets? Published, ApplicationReadSide? ReadSide);

    sealed record PublishedSecrets(ResolvedSecretRef Storage, ResolvedSecretRef? NotesToken);
}
