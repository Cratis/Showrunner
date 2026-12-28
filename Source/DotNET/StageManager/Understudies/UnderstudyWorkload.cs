// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Builds the CronJobs and Jobs an <see cref="Understudy"/> schedules. Nothing secret is copied into them: credentials, connection strings, the Vault token
/// and the certificate are read from their Secrets by the pod itself.
/// </summary>
public static class UnderstudyWorkload
{
    const string WorkVolume = "work";
    const string BackupsVolume = "backups";
    const string LegacyVolume = "legacy-backups";
    const string VaultCaVolume = "vault-ca";
    const string WorkPath = "/work";
    const string ContainerName = "understudy";

    /// <summary>
    /// Builds the CronJob that backs up the databases and prunes.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production it backs up.</param>
    /// <param name="options">The options of the operator.</param>
    /// <returns>The CronJob.</returns>
    public static V1CronJob BackupCronJob(Understudy understudy, Production production, UnderstudyOptions options) =>
        CronJob(understudy, UnderstudyNames.For(understudy).BackupCronJob, UnderstudyJobKinds.Backup, understudy.Spec.Schedule, JobSpec(understudy, production, options, UnderstudyJobKinds.Backup));

    /// <summary>
    /// Builds the CronJob that backs up the keys.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production it backs up.</param>
    /// <param name="options">The options of the operator.</param>
    /// <returns>The CronJob.</returns>
    public static V1CronJob KeysCronJob(Understudy understudy, Production production, UnderstudyOptions options)
    {
        var job = JobSpec(understudy, production, options, UnderstudyJobKinds.Keys);
        job.PodFailurePolicy = KeysPodFailurePolicy();
        return CronJob(understudy, UnderstudyNames.For(understudy).KeysCronJob, UnderstudyJobKinds.Keys, understudy.Spec.Keys!.Schedule, job);
    }

    /// <summary>
    /// Builds the Job that takes a snapshot of the whole Vault.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production it backs up.</param>
    /// <param name="options">The options of the operator.</param>
    /// <param name="request">The value of the request annotation.</param>
    /// <returns>The Job.</returns>
    public static V1Job VaultSnapshotJob(Understudy understudy, Production production, UnderstudyOptions options, string request) => new()
    {
        ApiVersion = "batch/v1",
        Kind = "Job",
        Metadata = UnderstudyMetadata.Create(understudy, UnderstudyNames.For(understudy).VaultSnapshotJob(request), UnderstudyJobKinds.VaultSnapshot),
        Spec = JobSpec(understudy, production, options, UnderstudyJobKinds.VaultSnapshot)
    };

    /// <summary>
    /// Builds the Job that copies the archives of the rolling backup script into the Understudy's layout.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production it backs up.</param>
    /// <param name="options">The options of the operator.</param>
    /// <returns>The Job.</returns>
    public static V1Job LegacyImportJob(Understudy understudy, Production production, UnderstudyOptions options) => new()
    {
        ApiVersion = "batch/v1",
        Kind = "Job",
        Metadata = UnderstudyMetadata.Create(understudy, UnderstudyNames.For(understudy).LegacyImportJob, UnderstudyJobKinds.ImportLegacy),
        Spec = JobSpec(understudy, production, options, UnderstudyJobKinds.ImportLegacy)
    };

    /// <summary>
    /// Builds the configuration a job is told.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production.</param>
    /// <param name="kind">What the job does.</param>
    /// <returns>The configuration.</returns>
    public static UnderstudyJobConfiguration Configuration(Understudy understudy, Production production, string kind) => new(
        kind,
        production.Metadata.Name,
        production.Spec.Version,
        understudy.Spec.DatabasePrefix,
        [.. understudy.Spec.Databases],
        HasVault(production),
        understudy.Spec.ToRetentionPolicy(production.Spec),
        understudy.Spec.Storage,
        understudy.Spec.Keys?.Storage,
        production.Spec.CapBackupAge(understudy.Spec.Keys?.MaxAgeDays ?? Catalog.RetentionPolicy.DefaultMaxAgeDays),
        VaultAddress(production),
        production.Spec.Database.SystemDatabaseName,
        understudy.Spec.LegacyImport?.Storage);

    /// <summary>
    /// Gets the address of the Vault of a Production: the one declared for an External Vault, the Service of the Vault Stage Manager runs for a Managed one.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns>The address, or an empty string when the Production has no Vault.</returns>
    public static string VaultAddress(Production production) => ManagedVault.AddressOf(production.Spec, ProductionNames.For(production)) ?? string.Empty;

    /// <summary>
    /// Gets whether the Production keeps its keys in a Vault. Without one they travel inside the events.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns>True when it has a Vault.</returns>
    public static bool HasVault(Production production) => !string.Equals(production.Spec.Vault.Mode, "None", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether the Production runs a Vault whose storage cannot take a snapshot. The storage of an external Vault is not known, so it is not ruled out.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns><see langword="true"/> when a snapshot can never be taken.</returns>
    public static bool HasVaultWithoutSnapshots(Production production) =>
        string.Equals(production.Spec.Vault.Mode, ProductionModes.Managed, StringComparison.OrdinalIgnoreCase) &&
        !production.Spec.Vault.Managed.IsProductionTier();

    static V1CronJob CronJob(Understudy understudy, string name, string kind, string schedule, V1JobSpec job) => new()
    {
        ApiVersion = "batch/v1",
        Kind = "CronJob",
        Metadata = UnderstudyMetadata.Create(understudy, name, kind),
        Spec = new()
        {
            Schedule = schedule,
            Suspend = understudy.Spec.Suspend,
            ConcurrencyPolicy = "Forbid",
            StartingDeadlineSeconds = 3600,
            SuccessfulJobsHistoryLimit = 3,
            FailedJobsHistoryLimit = 5,
            JobTemplate = new()
            {
                Metadata = new() { Labels = UnderstudyMetadata.Create(understudy, name, kind).Labels },
                Spec = job
            }
        }
    };

    static V1JobSpec JobSpec(Understudy understudy, Production production, UnderstudyOptions options, string kind)
    {
        var labels = UnderstudyMetadata.Create(understudy, understudy.Metadata.Name, kind).Labels;
        var volumes = new List<V1Volume> { new() { Name = WorkVolume, EmptyDir = new() { SizeLimit = new ResourceQuantity(understudy.Spec.WorkSize) } } };
        var mounts = new List<V1VolumeMount> { new() { Name = WorkVolume, MountPath = WorkPath } };
        var storage = string.Equals(kind, UnderstudyJobKinds.Backup, StringComparison.Ordinal) || string.Equals(kind, UnderstudyJobKinds.ImportLegacy, StringComparison.Ordinal) ? understudy.Spec.Storage : understudy.Spec.Keys!.Storage;
        if (string.Equals(storage.Provider, ObjectStorageProviders.Volume, StringComparison.Ordinal))
        {
            volumes.Add(new() { Name = BackupsVolume, PersistentVolumeClaim = new() { ClaimName = storage.VolumeClaimName } });
            mounts.Add(new() { Name = BackupsVolume, MountPath = UnderstudyJobEnvironment.VolumePath });
        }

        if (string.Equals(kind, UnderstudyJobKinds.ImportLegacy, StringComparison.Ordinal) && understudy.Spec.LegacyImport is { } legacy && string.Equals(legacy.Storage.Provider, ObjectStorageProviders.Volume, StringComparison.Ordinal))
        {
            volumes.Add(new() { Name = LegacyVolume, PersistentVolumeClaim = new() { ClaimName = legacy.Storage.VolumeClaimName, ReadOnlyProperty = true } });
            mounts.Add(new() { Name = LegacyVolume, MountPath = UnderstudyJobEnvironment.LegacyVolumePath, ReadOnlyProperty = true });
        }

        var job = new V1JobSpec
        {
            BackoffLimit = 0,
            Template = new()
            {
                Metadata = new() { Labels = labels },
                Spec = new()
                {
                    RestartPolicy = "Never",
                    SecurityContext = new()
                    {
                        RunAsNonRoot = true,
                        SeccompProfile = new() { Type = "RuntimeDefault" },
                        SupplementalGroups = string.Equals(kind, UnderstudyJobKinds.ImportLegacy, StringComparison.Ordinal) ? understudy.Spec.LegacyImport?.SupplementalGroups.Cast<long?>().ToList() : null
                    },
                    Containers =
                    [
                        new()
                        {
                            Name = ContainerName,
                            Image = string.IsNullOrEmpty(understudy.Spec.Image) ? options.DefaultImage : understudy.Spec.Image,
                            Args = [UnderstudyJobKinds.Command, kind],
                            Env = Environment(understudy, production, kind),
                            VolumeMounts = mounts,
                            SecurityContext = new()
                            {
                                AllowPrivilegeEscalation = false,
                                ReadOnlyRootFilesystem = true,
                                Capabilities = new() { Drop = ["ALL"] }
                            }
                        }
                    ],
                    Volumes = volumes
                }
            }
        };
        MountVaultCaBundle(job.Template.Spec, kind, understudy.Spec.Keys?.VaultCaBundle);
        return job;
    }

    static V1PodFailurePolicy KeysPodFailurePolicy() => new()
    {
        Rules =
        [
            new()
            {
                Action = "FailJob",
                OnExitCodes = new()
                {
                    ContainerName = ContainerName,
                    OperatorProperty = "In",
                    Values = [UnderstudyJobRunner.VaultAccessDenied]
                }
            }
        ]
    };

    static void MountVaultCaBundle(V1PodSpec pod, string kind, UnderstudyVaultCaBundle? bundle)
    {
        if (bundle is null || (kind != UnderstudyJobKinds.Keys && kind != UnderstudyJobKinds.VaultSnapshot))
        {
            return;
        }

        var item = new V1KeyToPath { Key = bundle.KeyOrDefault(), Path = UnderstudyVaultCaBundle.DefaultKey };
        pod.Volumes.Add(!string.IsNullOrWhiteSpace(bundle.SecretName)
            ? new() { Name = VaultCaVolume, Secret = new() { SecretName = bundle.SecretName, Items = [item] } }
            : new() { Name = VaultCaVolume, ConfigMap = new() { Name = bundle.ConfigMapName, Items = [item] } });
        var container = pod.Containers[0];
        container.VolumeMounts.Add(new() { Name = VaultCaVolume, MountPath = UnderstudyJobEnvironment.VaultCaBundleDirectory, ReadOnlyProperty = true });
        container.Env.Add(new() { Name = UnderstudyJobEnvironment.VaultCaBundle, Value = $"{UnderstudyJobEnvironment.VaultCaBundleDirectory}/{UnderstudyVaultCaBundle.DefaultKey}" });
    }

    static List<V1EnvVar> Environment(Understudy understudy, Production production, string kind)
    {
        var names = ProductionNames.For(production);
        var environment = new List<V1EnvVar>
        {
            new() { Name = UnderstudyJobEnvironment.Configuration, Value = Configuration(understudy, production, kind).ToJson() },
            new() { Name = UnderstudyJobEnvironment.WorkDirectory, Value = WorkPath },
            FromSecret(UnderstudyJobEnvironment.ChronicleConnection, understudy.Spec.Target?.ChronicleConnectionSecretName ?? names.Connection, ProductionSecretReference.DefaultKey)
        };

        if (kind == UnderstudyJobKinds.ImportLegacy)
        {
            environment.AddRange(Credentials(UnderstudyJobEnvironment.StoragePrefix, understudy.Spec.Storage));
            environment.AddRange(Credentials(UnderstudyJobEnvironment.LegacyStoragePrefix, understudy.Spec.LegacyImport!.Storage));
            return environment;
        }

        if (kind == UnderstudyJobKinds.Backup)
        {
            var database = production.Spec.Database.IsExternal() ? production.Spec.Database.ConnectionSecretName : names.MongoDBConnection;
            environment.Add(FromSecret(UnderstudyJobEnvironment.MongoDBConnection, database, ProductionSecretReference.DefaultKey));
            environment.AddRange(Credentials(UnderstudyJobEnvironment.StoragePrefix, understudy.Spec.Storage));
            return environment;
        }

        var keys = understudy.Spec.Keys!;
        environment.AddRange(Credentials(UnderstudyJobEnvironment.KeysStoragePrefix, keys.Storage));
        environment.Add(FromSecret(UnderstudyJobEnvironment.VaultToken, keys.VaultTokenSecret.Name, keys.VaultTokenSecret.Key ?? UnderstudyKeys.DefaultTokenKey));
        environment.Add(FromSecret(UnderstudyJobEnvironment.KeysCertificate, keys.CertificateSecretNameOf(understudy.Metadata.Name), keys.CertificateSecret.Key ?? UnderstudyKeys.DefaultCertificateKey));
        return environment;
    }

    static IEnumerable<V1EnvVar> Credentials(string prefix, UnderstudyStorage storage)
    {
        switch (storage.Provider)
        {
            case ObjectStorageProviders.S3:
                yield return FromSecret(prefix + UnderstudyJobEnvironment.AccessKey, storage.CredentialsSecretName, UnderstudyStorage.AccessKeyKey);
                yield return FromSecret(prefix + UnderstudyJobEnvironment.SecretKey, storage.CredentialsSecretName, UnderstudyStorage.SecretKeyKey);
                break;

            case ObjectStorageProviders.AzureBlob:
                yield return FromSecret(prefix + UnderstudyJobEnvironment.AccountName, storage.CredentialsSecretName, UnderstudyStorage.AccountNameKey);
                yield return FromSecret(prefix + UnderstudyJobEnvironment.AccountKey, storage.CredentialsSecretName, UnderstudyStorage.AccountKeyKey);
                break;
        }
    }

    static V1EnvVar FromSecret(string name, string secret, string key) => new()
    {
        Name = name,
        ValueFrom = new() { SecretKeyRef = new() { Name = secret, Key = key } }
    };
}
