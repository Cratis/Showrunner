// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Import;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Keys;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Brings an Understudy into the cluster, or says why it cannot be: checks the spec and the inputs it names, enforces the bucket rules, schedules the backup CronJobs,
/// reads the catalog for the status, and reports the outcome of the jobs that finished. Nothing is scheduled until every input the Understudy names is in hand.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="storages">The factory of object storage.</param>
/// <param name="reporter">The reporter.</param>
/// <param name="options">The options of the operator.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class UnderstudyReconciler(
    IUnderstudyCluster cluster,
    IObjectStorageFactory storages,
    UnderstudyReporter reporter,
    UnderstudyOptions options,
    TimeProvider time,
    ILogger<UnderstudyReconciler> logger)
{
    const int ReportedJobsKept = 50;
    static readonly TimeSpan _matchSlack = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Reconciles the Understudy and writes its status.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The phase the Understudy ended in.</returns>
    public async Task<UnderstudyPhase> ReconcileAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        understudy.Status ??= new();
        var status = new UnderstudyStatusBuilder(understudy, time);
        await RunAsync(understudy, status, cancellationToken);
        status.Write();
        await cluster.UpdateStatusAsync(understudy, cancellationToken);
        logger.UnderstudyPhase(understudy.Metadata.NamespaceProperty, understudy.Metadata.Name, status.Phase);
        return status.Phase;
    }

    /// <summary>
    /// Reads the credentials a storage needs from its Secret and builds its settings.
    /// </summary>
    /// <param name="namespace">The namespace of the Secret.</param>
    /// <param name="spec">The spec of the storage.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The settings, or what is missing from the Secret.</returns>
    internal async Task<(ObjectStorageSettings? Settings, string? Missing)> SettingsAsync(string @namespace, UnderstudyStorage spec, CancellationToken cancellationToken)
    {
        async Task<string?> ValueAsync(string key) => await cluster.GetSecretValueAsync(@namespace, spec.CredentialsSecretName, key, cancellationToken);

        switch (spec.Provider)
        {
            case ObjectStorageProviders.S3:
                var accessKey = await ValueAsync(UnderstudyStorage.AccessKeyKey);
                var secretKey = await ValueAsync(UnderstudyStorage.SecretKeyKey);
                return accessKey is null || secretKey is null
                    ? (null, $"The Secret '{spec.CredentialsSecretName}' must hold the keys '{UnderstudyStorage.AccessKeyKey}' and '{UnderstudyStorage.SecretKeyKey}'.")
                    : (Settings(spec) with { AccessKey = accessKey, SecretKey = secretKey }, null);

            case ObjectStorageProviders.AzureBlob:
                var account = await ValueAsync(UnderstudyStorage.AccountNameKey);
                var key = await ValueAsync(UnderstudyStorage.AccountKeyKey);
                return account is null || key is null
                    ? (null, $"The Secret '{spec.CredentialsSecretName}' must hold the keys '{UnderstudyStorage.AccountNameKey}' and '{UnderstudyStorage.AccountKeyKey}'.")
                    : (Settings(spec) with { AccountName = account, AccountKey = key }, null);

            default:
                return (Settings(spec), null);
        }
    }

    static IReadOnlyList<LastBackupStatus> LastBackupsOf(IEnumerable<CatalogEntry> entries)
    {
        var latestPerScope = entries
            .GroupBy(entry => entry.Manifest.Scope)
            .Select(group => group.OrderByDescending(entry => entry.Manifest.TakenAt).First())
            .ToList();

        return
        [
            .. latestPerScope
                .SelectMany(entry => entry.Manifest.Entries.Select(item => (entry.Manifest.TakenAt, Item: item)))
                .GroupBy(pair => pair.Item.Type)
                .OrderBy(group => group.Key)
                .Select(group => new LastBackupStatus
                {
                    Type = group.Key,
                    TakenAt = group.Max(pair => pair.TakenAt),
                    SizeBytes = group.Sum(pair => pair.Item.SizeBytes),
                    Files = group.Count()
                })
        ];
    }

    static IEnumerable<CatalogEntry> BackupsForJob(string kind, List<CatalogEntry> data, List<CatalogEntry> keys) => kind switch
    {
        UnderstudyJobKinds.Backup => data,
        UnderstudyJobKinds.Keys => keys.Where(entry => !entry.Manifest.Scope.IsVaultSnapshot),
        UnderstudyJobKinds.VaultSnapshot => keys.Where(entry => entry.Manifest.Scope.IsVaultSnapshot),
        _ => keys
    };

    static UnderstudyPhase PhaseOf(bool degraded, int lastBackups)
    {
        if (degraded)
        {
            return UnderstudyPhase.Degraded;
        }

        return lastBackups > 0 ? UnderstudyPhase.Healthy : UnderstudyPhase.Scheduled;
    }

    /// <summary>
    /// For key backups, waits for the Job controller to set the terminal reason used in the fact. A pod can be counted as failed earlier.
    /// </summary>
    /// <param name="job">The backup Job.</param>
    /// <returns>Whether the job has finished.</returns>
    static bool Finished(V1Job job) => job.Status?.Succeeded > 0 || (KindOf(job) == UnderstudyJobKinds.Keys
        ? FailedCondition(job) is not null
        : job.Status?.Failed > 0);

    static V1JobCondition? FailedCondition(V1Job job) => job.Status?.Conditions?.FirstOrDefault(item => item.Type == "Failed" && item.Status == "True");

    static bool VaultAccessWasDenied(V1Job job) => KindOf(job) == UnderstudyJobKinds.Keys && FailedCondition(job)?.Reason == "PodFailurePolicy";

    static string FailureReasonOf(V1Job job, string kind)
    {
        var condition = job.Status.Conditions?.FirstOrDefault(item => item.Type == "Failed");
        return VaultAccessWasDenied(job)
            ? KeyBackupJob.AccessDeniedMessage
            : $"The {kind} job failed ({condition?.Reason ?? "Failed"}). See the log of its pod.";
    }

    static DateTimeOffset FinishedAt(V1Job job) =>
        new(DateTime.SpecifyKind(job.Status?.CompletionTime ?? job.Status?.Conditions?.Select(condition => condition.LastTransitionTime).FirstOrDefault(time => time is not null) ?? DateTime.UnixEpoch, DateTimeKind.Utc), TimeSpan.Zero);

    static string KindOf(V1Job job) => job.Metadata.Labels is { } labels && labels.TryGetValue(UnderstudyMetadata.KindLabel, out var kind) ? kind : UnderstudyJobKinds.Backup;

    static JobOutcome LatestJobOutcome(List<V1Job> jobs)
    {
        var lastKeys = jobs.LastOrDefault(job => KindOf(job) == UnderstudyJobKinds.Keys);
        return new(
            jobs.LastOrDefault(job => KindOf(job) == UnderstudyJobKinds.Backup) is { } lastData && lastData.Status.Failed > 0,
            lastKeys is not null && FailedCondition(lastKeys) is not null,
            lastKeys is not null && VaultAccessWasDenied(lastKeys));
    }

    static void ReportProductionSecrets(Production production, UnderstudyStatusBuilder status)
    {
        var secrets = ProductionRestoreSecrets.For(production).Select(name => $"'{name}'").ToArray();
        status.Set(
            UnderstudyConditions.ProductionSecretsIncluded,
            false,
            "NotIncluded",
            $"The backups do not include the Secrets {string.Join(", ", secrets[..^1])} and {secrets[^1]}. Keep an encrypted copy of them; a restore needs them.");
    }

    async Task RunAsync(Understudy understudy, UnderstudyStatusBuilder status, CancellationToken cancellationToken)
    {
        var problems = UnderstudyValidator.Validate(understudy.Spec);
        if (problems.Count > 0)
        {
            status.Set(UnderstudyConditions.SpecValid, false, problems[0].Reason, string.Join(' ', problems.Select(problem => problem.Message)));
            status.End(UnderstudyPhase.Blocked);
            return;
        }

        status.Set(UnderstudyConditions.SpecValid, true, "Valid", "The spec is valid.");
        var @namespace = understudy.Metadata.NamespaceProperty;
        var production = understudy.Spec.Target?.ToProduction(@namespace) ?? await cluster.GetProductionAsync(@namespace, understudy.Spec.ProductionRef, cancellationToken);
        if (production is null)
        {
            status.Set(UnderstudyConditions.ProductionFound, false, "ProductionNotFound", $"The Production '{understudy.Spec.ProductionRef}' does not exist in this namespace.");
            status.End(UnderstudyPhase.Blocked);
            return;
        }

        if (string.IsNullOrEmpty(production.Status?.ConnectionSecretName))
        {
            status.Set(UnderstudyConditions.ProductionFound, false, "ConnectionNotAvailable", $"The Production '{production.Metadata.Name}' has not written its connection Secret yet.");
            status.End(UnderstudyPhase.Blocked);
            return;
        }

        status.Set(UnderstudyConditions.ProductionFound, true, "Found", $"Backing up the Production '{production.Metadata.Name}'.");
        if (understudy.Spec.Target is null)
        {
            ReportProductionSecrets(production, status);
        }

        var data = await SettingsAsync(@namespace, understudy.Spec.Storage, cancellationToken);
        if (data.Missing is not null)
        {
            status.Set(UnderstudyConditions.StorageReady, false, "SecretNotFound", data.Missing);
            status.End(UnderstudyPhase.Blocked);
            return;
        }

        var catalogs = new List<CatalogEntry>();
        var keyCatalogs = new List<CatalogEntry>();
        var (storageOk, unclaimed) = await InspectDataAsync(understudy, production, data.Settings!, status, catalogs, cancellationToken);

        var keysReady = await PrepareKeysAsync(understudy, production, status, keyCatalogs, cancellationToken);

        await cluster.ApplyAsync(UnderstudyWorkload.BackupCronJob(understudy, production, options), cancellationToken);
        if (understudy.Spec.LegacyImport is not null)
        {
            // Created once and kept: its existence is what makes the import run only once. Delete the Job to run it again.
            await cluster.TryCreateAsync(UnderstudyWorkload.LegacyImportJob(understudy, production, options), cancellationToken);
        }

        if (keysReady)
        {
            await cluster.ApplyAsync(UnderstudyWorkload.KeysCronJob(understudy, production, options), cancellationToken);
            await RequestVaultSnapshotAsync(understudy, production, status, cancellationToken);
        }

        if (understudy.Spec.Suspend)
        {
            status.Set(UnderstudyConditions.Scheduled, true, "Suspended", "The backups are paused.");
        }
        else
        {
            status.Set(UnderstudyConditions.Scheduled, true, "Scheduled", $"Databases are backed up on '{understudy.Spec.Schedule}'.");
        }

        var outcome = await ReportJobsAsync(understudy, production, catalogs, keyCatalogs, cancellationToken);
        var last = LastBackupsOf(catalogs).Concat(LastBackupsOf(keyCatalogs)).ToList();
        understudy.Status.LastBackups = last;
        understudy.Status.Unclaimed = [.. unclaimed];

        var healthy = !outcome.DataFailed && !outcome.KeysFailed;
        if (outcome.VaultAccessDenied)
        {
            status.Set(UnderstudyConditions.BackupsHealthy, false, nameof(UnderstudyJobRunner.VaultAccessDenied), KeyBackupJob.AccessDeniedMessage);
        }
        else if (!healthy)
        {
            status.Set(UnderstudyConditions.BackupsHealthy, false, "LatestRunFailed", "The latest backup run failed. See the Kubernetes events of this Understudy and the log of its job.");
        }
        else if (last.Count > 0)
        {
            status.Set(UnderstudyConditions.BackupsHealthy, true, "Healthy", "The latest backup run succeeded.");
        }
        else
        {
            status.Set(UnderstudyConditions.BackupsHealthy, false, "NoBackupYet", "No backup has been taken yet.");
        }

        var keysRefused = understudy.Spec.Keys is not null && UnderstudyWorkload.HasVault(production) && !keysReady;
        var degraded = !healthy || !storageOk || keysRefused;
        reporter.Observe(production.Metadata.Name, last, !degraded, unclaimed.Count);
        status.End(PhaseOf(degraded, last.Count));
    }

    ObjectStorageSettings Settings(UnderstudyStorage spec) => new()
    {
        Provider = spec.Provider,
        Endpoint = spec.Endpoint,
        Region = spec.Region,
        Bucket = spec.Bucket,
        PathStyle = spec.PathStyle,
        BlobServiceUrl = spec.BlobServiceUrl,
        Prefix = spec.Prefix,
        VolumePath = UnderstudyJobEnvironment.VolumePath
    };

    async Task<(bool Reachable, IReadOnlyList<string> Unclaimed)> InspectDataAsync(
        Understudy understudy,
        Production production,
        ObjectStorageSettings settings,
        UnderstudyStatusBuilder status,
        List<CatalogEntry> catalog,
        CancellationToken cancellationToken)
    {
        if (settings.Provider == ObjectStorageProviders.Volume)
        {
            // The operator does not mount the volume, so it can read neither the bucket rules nor the catalog.
            status.Set(UnderstudyConditions.StorageReady, true, "Volume", "Backups are written to a volume. The operator does not read it, so the catalog is not in this status.");
            status.Set(UnderstudyConditions.LifecycleEnforced, false, "NotSupported", "A volume has no expiry rule. Pruning keeps the maximum age while the backup job runs.");
            return (true, []);
        }

        var storage = storages.Create(settings);
        try
        {
            var days = production.Spec.CapBackupAge(understudy.Spec.MaxAgeDays);
            var applied = false;
            BucketState? state = null;
            try
            {
                applied = await storage.TryEnforceExpiryAsync(days, cancellationToken);
                state = await storage.InspectAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // A service without bucket lifecycle rules (not every S3 service has them) must not make a bucket that can be read look unreachable.
            }

            status.Set(UnderstudyConditions.StorageReady, true, "Reachable", "The bucket can be reached.");
            if (state?.ExpiryDays == days)
            {
                status.Set(UnderstudyConditions.LifecycleEnforced, true, "Enforced", $"The bucket expires every object after {days} days.");
            }
            else
            {
                status.Set(UnderstudyConditions.LifecycleEnforced, false, applied ? "NotReadBack" : "NotSupported", $"The {storage.Provider} provider does not show an expiry rule of {days} days. Retention then depends on the backup job running.");
            }

            var name = understudy.Spec.NameOfProduction();
            catalog.AddRange(await new BackupCatalog(storage).ListAsync(name, understudy.Spec.ToRetentionPolicy(production.Spec), time.GetUtcNow(), cancellationToken));
            await using var plan = await storage.OpenReadAsync(PlanReport.KeyOf(name), cancellationToken);
            return (true, plan is null ? [] : PlanReport.FromJson(plan).Unclaimed);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            status.Set(UnderstudyConditions.StorageReady, false, "Unreachable", $"The bucket could not be read ({exception.GetType().Name}).");
            return (false, []);
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }

    async Task<bool> PrepareKeysAsync(Understudy understudy, Production production, UnderstudyStatusBuilder status, List<CatalogEntry> catalog, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Keys is not { } keys)
        {
            return false;
        }

        if (!UnderstudyWorkload.HasVault(production))
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "NoVault", "The Production has no Vault, so its keys travel inside the Events backups and nothing separate is taken.");
            return false;
        }

        if (string.IsNullOrEmpty(UnderstudyWorkload.VaultAddress(production)))
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "VaultAddressMissing", "The Production names no Vault address.");
            return false;
        }

        var @namespace = understudy.Metadata.NamespaceProperty;
        var certificate = await cluster.GetSecretValueAsync(@namespace, keys.CertificateSecretNameOf(understudy.Metadata.Name), keys.CertificateSecret.Key ?? UnderstudyKeys.DefaultCertificateKey, cancellationToken);
        var token = await cluster.GetSecretValueAsync(@namespace, keys.VaultTokenSecret.Name, keys.VaultTokenSecret.Key ?? UnderstudyKeys.DefaultTokenKey, cancellationToken);
        if (certificate is null || token is null)
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "SecretNotFound", "The Secrets of the certificate and the Vault token must exist and hold their keys.");
            return false;
        }

        if (certificate.Contains("PRIVATE KEY", StringComparison.Ordinal))
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "CertificateHasPrivateKey", "The certificate Secret holds a private key. Keys are encrypted to the public certificate only; keep the private key out of the cluster.");
            return false;
        }

        try
        {
            using var parsed = KeyEncryptor.CertificateFromPem(certificate);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "CertificateInvalid", "The certificate Secret does not hold a certificate in PEM form.");
            return false;
        }

        if (keys.VaultCaBundle is { } bundle && !await CheckVaultCaBundleAsync(@namespace, bundle, status, cancellationToken))
        {
            return false;
        }

        var settings = await SettingsAsync(@namespace, keys.Storage, cancellationToken);
        if (settings.Missing is not null)
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "SecretNotFound", settings.Missing);
            return false;
        }

        var storage = storages.Create(settings.Settings!);
        try
        {
            var keysDays = production.Spec.CapBackupAge(keys.MaxAgeDays);
            var check = await KeyBucketGuard.EnsureAsync(storage, keysDays, cancellationToken);
            status.Set(UnderstudyConditions.KeyBackupsReady, check.Holds, check.Reason, check.Message);
            if (check.Holds)
            {
                catalog.AddRange(await new BackupCatalog(storage).ListAsync(understudy.Spec.NameOfProduction(), understudy.Spec.ToRetentionPolicy(production.Spec) with { MaxAgeDays = keysDays }, time.GetUtcNow(), cancellationToken));
            }

            return check.Holds;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "Unreachable", $"The keys bucket could not be read ({exception.GetType().Name}).");
            return false;
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }

    async Task<bool> CheckVaultCaBundleAsync(string @namespace, UnderstudyVaultCaBundle bundle, UnderstudyStatusBuilder status, CancellationToken cancellationToken)
    {
        var isSecret = !string.IsNullOrWhiteSpace(bundle.SecretName);
        var name = isSecret ? bundle.SecretName : bundle.ConfigMapName;
        var key = bundle.KeyOrDefault();
        var pem = isSecret
            ? await cluster.GetSecretValueAsync(@namespace, name, key, cancellationToken)
            : await cluster.GetConfigMapValueAsync(@namespace, name, key, cancellationToken);
        if (pem is null)
        {
            var source = isSecret ? "Secret" : "ConfigMap";
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "VaultCaBundleNotFound", $"The Vault CA bundle requires the {source} '{name}' with key '{key}'.");
            return false;
        }

        try
        {
            using var parsed = VaultCaBundle.FromPem(pem);
            return true;
        }
        catch (InvalidVaultCaBundle exception)
        {
            status.Set(UnderstudyConditions.KeyBackupsReady, false, "VaultCaBundleInvalid", exception.Message);
            return false;
        }
    }

    async Task RequestVaultSnapshotAsync(Understudy understudy, Production production, UnderstudyStatusBuilder status, CancellationToken cancellationToken)
    {
        var annotations = understudy.Metadata.Annotations;
        if (annotations is null || !annotations.TryGetValue(UnderstudyMetadata.VaultSnapshotAnnotation, out var request) || string.IsNullOrEmpty(request))
        {
            return;
        }

        if (UnderstudyWorkload.HasVaultWithoutSnapshots(production))
        {
            // Vault answers a snapshot request only with Raft storage, so a job here could only fail.
            status.Set(UnderstudyConditions.VaultSnapshotAccepted, false, "FileStorage", "The Vault of this Production runs in the Development tier, whose file storage cannot take a snapshot. No snapshot is taken. The key backups still run.");
            return;
        }

        if (!string.Equals(understudy.Status.LastVaultSnapshotRequest, request, StringComparison.Ordinal))
        {
            await cluster.TryCreateAsync(UnderstudyWorkload.VaultSnapshotJob(understudy, production, options, request), cancellationToken);
            understudy.Status.LastVaultSnapshotRequest = request;
        }

        status.Set(UnderstudyConditions.VaultSnapshotAccepted, true, "Accepted", $"The Vault snapshot asked for with '{request}' was given a job. The events of this Understudy and the log of the job say how it went.");
    }

    async Task<JobOutcome> ReportJobsAsync(Understudy understudy, Production production, List<CatalogEntry> data, List<CatalogEntry> keys, CancellationToken cancellationToken)
    {
        var jobs = (await cluster.ListJobsAsync(understudy.Metadata.NamespaceProperty, understudy.Metadata.Name, cancellationToken))
            .Where(Finished)
            .OrderBy(FinishedAt)
            .ToList();

        var reported = understudy.Status.ReportedJobs.ToList();
        foreach (var job in jobs.Where(job => !reported.Contains(job.Metadata.Name)))
        {
            var kind = KindOf(job);
            try
            {
            if (job.Status.Succeeded > 0 && kind == UnderstudyJobKinds.ImportLegacy)
            {
                // Imported runs carry the time the old script took them, not the time of this job, so they are found by what marks them.
                var imported = data.Where(entry => entry.Manifest.ChronicleVersion == LegacyBackupImporter.ImportedVersion).ToList();
                if (imported.Count == 0)
                {
                    // The catalog this pass read may predate the end of the job. Look again on the next pass.
                    continue;
                }

                foreach (var entry in imported)
                {
                    await reporter.BackupTakenAsync(understudy, entry, kind, cancellationToken);
                }
            }
            else if (job.Status.Succeeded > 0)
            {
                var started = new DateTimeOffset(DateTime.SpecifyKind(job.Status.StartTime ?? DateTime.UnixEpoch, DateTimeKind.Utc), TimeSpan.Zero);
                var finished = FinishedAt(job);
                foreach (var entry in BackupsForJob(kind, data, keys).Where(entry => entry.Manifest.TakenAt >= started - _matchSlack && entry.Manifest.TakenAt <= finished + _matchSlack))
                {
                    await reporter.BackupTakenAsync(understudy, entry, kind, cancellationToken);
                }
            }
            else
            {
                await reporter.BackupFailedAsync(understudy, production.Metadata.Name, job.Metadata.Name, kind, FinishedAt(job), FailureReasonOf(job, kind), cancellationToken);
            }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // A sink that cannot be reached must not stop the status from being written. The job stays unreported, so the next pass publishes it again.
                logger.ReportingFailed(understudy.Metadata.NamespaceProperty, understudy.Metadata.Name, job.Metadata.Name, exception.GetType().Name);
                continue;
            }

            reported.Add(job.Metadata.Name);
        }

        understudy.Status.ReportedJobs = [.. reported.TakeLast(ReportedJobsKept)];
        return LatestJobOutcome(jobs);
    }

    sealed record JobOutcome(bool DataFailed, bool KeysFailed, bool VaultAccessDenied);
}
