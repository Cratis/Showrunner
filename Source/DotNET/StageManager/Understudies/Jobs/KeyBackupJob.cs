// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Discovery;
using Cratis.Showrunner.StageManager.Understudies.Keys;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.Jobs;

/// <summary>
/// Backs up the keys of a Production, one run per namespace and one for any remaining secrets, each encrypted to the customer's public certificate.
/// It checks the bucket rules before any key is touched and refuses to start when they are not in place. Plaintext exists only in memory and is cleared once encrypted.
/// </summary>
/// <param name="storage">The storage of the keys bucket.</param>
/// <param name="directory">The Chronicle directory.</param>
/// <param name="vault">The Vault reader.</param>
/// <param name="certificate">The public certificate the keys are encrypted to.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
public class KeyBackupJob(
    IObjectStorage storage,
    IChronicleDirectory directory,
    IVaultKeyReader vault,
    X509Certificate2 certificate,
    TimeProvider time,
    ILogger<KeyBackupJob> logger)
{
    /// <summary>
    /// The name of the file of an encrypted keys backup.
    /// </summary>
    public const string KeysFile = "Keys.cms";

    /// <summary>
    /// The name of the file of a Vault snapshot.
    /// </summary>
    public const string SnapshotFile = "VaultSnapshot.cms";

    /// <summary>
    /// The safe guidance for a backup token that Vault refused.
    /// </summary>
    internal const string AccessDeniedMessage = "Vault refused the backup token. Check that it is valid and has not expired, and that its policy allows list on secret/metadata/ and secret/metadata/*, and read on secret/data/*. Update the policy as described in keys-and-erasure.md.";

    /// <summary>
    /// Backs up the keys of every namespace and the remaining secrets in the mount.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What the run did.</returns>
    public async Task<KeyBackupResult> RunAsync(UnderstudyJobConfiguration configuration, CancellationToken cancellationToken)
    {
        if (!configuration.HasVault)
        {
            // Without a Vault the keys travel inside the events, so there is nothing separate to take.
            return new([], [], null, new(0, 0, 0));
        }

        var check = await KeyBucketGuard.EnsureAsync(storage, configuration.KeysMaxAgeDays, cancellationToken);
        if (!check.Holds)
        {
            logger.KeyBackupsRefused(configuration.Production, check.Reason);
            return new([], [], check, new(0, 0, 0));
        }

        var run = new KeyBackupRun(configuration, Truncate(time.GetUtcNow()));
        var namespaces = await BackupNamespacesAsync(run, cancellationToken);
        var mount = await BackupRemainingAsync(run, namespaces.Covered, cancellationToken);
        if (mount.Manifest is { } manifest)
        {
            namespaces.Taken.Add(manifest);
        }

        if (mount.Failure is { } failure)
        {
            logger.MountKeysBackupFailed(configuration.Production, failure.Reason);
            namespaces.Failed.Add(failure);
        }

        if (!namespaces.FoundKeys && !mount.FoundKeys)
        {
            if (namespaces.Failed.Count == 0)
            {
                const string reason = "No keys were found in the Vault mount. Check that it is the Chronicle KV v2 mount.";
                logger.MountKeysBackupFailed(configuration.Production, reason);
                namespaces.Failed.Add(new(null, null, reason));
            }

            // Do not prune or write empty namespace backups on the strength of a marker-only or empty mount.
            return new(namespaces.Taken, namespaces.Failed, check, new(0, 0, 0));
        }

        await BackupEmptyNamespacesAsync(run, namespaces, cancellationToken);
        var pruned = await PruneAfterSuccessfulBackupAsync(configuration, namespaces, cancellationToken);
        return new(namespaces.Taken, namespaces.Failed, check, pruned);
    }

    /// <summary>
    /// Takes a snapshot of the whole Vault, on demand.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What the run did.</returns>
    public async Task<KeyBackupResult> SnapshotAsync(UnderstudyJobConfiguration configuration, CancellationToken cancellationToken)
    {
        var check = await KeyBucketGuard.EnsureAsync(storage, configuration.KeysMaxAgeDays, cancellationToken);
        if (!check.Holds)
        {
            logger.KeyBackupsRefused(configuration.Production, check.Reason);
            return new([], [], check, new(0, 0, 0));
        }

        var takenAt = Truncate(time.GetUtcNow());
        var runPrefix = BackupLayout.RunPrefix(configuration.Production, null, null, takenAt);
        var plaintext = await vault.TakeSnapshotAsync(cancellationToken);
        try
        {
            var manifest = await WriteAsync(configuration, null, null, takenAt, runPrefix, BackupType.VaultSnapshot, SnapshotFile, plaintext, cancellationToken);
            logger.VaultSnapshotTaken(configuration.Production);
            return new([manifest], [], check, new(0, 0, 0));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    static DateTimeOffset Truncate(DateTimeOffset moment) => new(moment.Year, moment.Month, moment.Day, moment.Hour, moment.Minute, moment.Second, TimeSpan.Zero);

    static bool IsVaultAccessDenied(Exception exception) =>
        exception is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden };

    static bool IsBackupFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is not VaultNotTrusted &&
        (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested);

    BackupFailure ReportNamespaceFailure(KeyBackupRun run, PlannedKeys keys, Exception exception)
    {
        // An exception message here could echo what Vault answered, so only its type is reported.
        var failure = new BackupFailure(keys.EventStore, keys.Namespace, $"The keys could not be backed up ({exception.GetType().Name}).");
        logger.ScopeFailed(run.Configuration.Production, keys.EventStore, keys.Namespace, failure.Reason);
        return failure;
    }

    Task<PruneResult> PruneAfterSuccessfulBackupAsync(UnderstudyJobConfiguration configuration, NamespaceBackups namespaces, CancellationToken cancellationToken)
    {
        if (namespaces.Failed.Count != 0)
        {
            return Task.FromResult(new PruneResult(0, 0, 0));
        }

        var policy = configuration.Retention with { MaxAgeDays = configuration.KeysMaxAgeDays };
        return new BackupPruner(storage, new BackupCatalog(storage)).PruneAsync(configuration.Production, policy, time.GetUtcNow(), cancellationToken);
    }

    async Task<NamespaceBackups> BackupNamespacesAsync(KeyBackupRun run, CancellationToken cancellationToken)
    {
        var topology = await directory.GetTopologyAsync(cancellationToken);
        var backups = new NamespaceBackups();
        foreach (var keys in topology.EventStores.SelectMany(store => store.Namespaces.Select(name => new PlannedKeys(store.Name, name))))
        {
            var earlierPath = keys.Path;
            var currentPath = keys.CurrentPath;
            backups.Covered.Add(earlierPath.Trim('/'));
            backups.Covered.Add(currentPath);
            var readingVault = true;
            try
            {
                // If Chronicle moves a key during the run, the current layout must be read after the earlier one.
                var secrets = (await vault.ReadTreeAsync(earlierPath, cancellationToken))
                    .Concat(await vault.ReadTreeAsync(currentPath, cancellationToken))
                    .ToList();
                readingVault = false;
                if (secrets.Count == 0)
                {
                    backups.Empty.Add(keys);
                    continue;
                }

                backups.FoundKeys |= secrets.Exists(secret => !VaultKeyPaths.IsMarker(secret.Path));
                backups.Taken.Add(await WriteNamespaceAsync(run, keys, secrets, cancellationToken));
            }
            catch (HttpRequestException exception) when (readingVault && IsVaultAccessDenied(exception))
            {
                logger.ScopeFailed(run.Configuration.Production, keys.EventStore, keys.Namespace, AccessDeniedMessage);
                backups.Failed.Add(new(keys.EventStore, keys.Namespace, AccessDeniedMessage) { VaultAccessDenied = true });
            }
            catch (Exception exception) when (IsBackupFailure(exception, cancellationToken))
            {
                backups.Failed.Add(ReportNamespaceFailure(run, keys, exception));
            }
        }

        return backups;
    }

    async Task BackupEmptyNamespacesAsync(KeyBackupRun run, NamespaceBackups backups, CancellationToken cancellationToken)
    {
        foreach (var keys in backups.Empty)
        {
            try
            {
                backups.Taken.Add(await WriteNamespaceAsync(run, keys, [], cancellationToken));
            }
            catch (Exception exception) when (IsBackupFailure(exception, cancellationToken))
            {
                backups.Failed.Add(ReportNamespaceFailure(run, keys, exception));
            }
        }
    }

    async Task<BackupManifest> WriteNamespaceAsync(
        KeyBackupRun run,
        PlannedKeys keys,
        IReadOnlyList<VaultSecret> secrets,
        CancellationToken cancellationToken)
    {
        var runPrefix = BackupLayout.RunPrefix(run.Configuration.Production, keys.EventStore, keys.Namespace, run.TakenAt);
        var manifest = await WriteKeysAsync(run.Configuration, keys.EventStore, keys.Namespace, run.TakenAt, runPrefix, secrets, cancellationToken);
        logger.KeysBackedUp(run.Configuration.Production, keys.EventStore, keys.Namespace);
        return manifest;
    }

    async Task<(BackupManifest? Manifest, bool FoundKeys, BackupFailure? Failure)> BackupRemainingAsync(
        KeyBackupRun run,
        IReadOnlySet<string> covered,
        CancellationToken cancellationToken)
    {
        var foundKeys = false;
        var readingVault = true;
        try
        {
            var remaining = await vault.ReadMountExceptAsync(covered, cancellationToken);
            readingVault = false;
            if (remaining.Count == 0)
            {
                return (null, false, null);
            }

            foundKeys = remaining.Any(secret => !VaultKeyPaths.IsMarker(secret.Path));
            var runPrefix = BackupLayout.ProductionKeysRunPrefix(run.Configuration.Production, run.TakenAt);
            var manifest = await WriteKeysAsync(run.Configuration, null, null, run.TakenAt, runPrefix, remaining, cancellationToken);
            logger.RemainingKeysBackedUp(run.Configuration.Production);
            return (manifest, foundKeys, null);
        }
        catch (HttpRequestException exception) when (readingVault && IsVaultAccessDenied(exception))
        {
            return (null, false, new(null, null, AccessDeniedMessage) { VaultAccessDenied = true });
        }
        catch (Exception exception) when (IsBackupFailure(exception, cancellationToken))
        {
            return (null, foundKeys, new(null, null, $"The remaining Vault secrets could not be backed up ({exception.GetType().Name})."));
        }
    }

    async Task<BackupManifest> WriteKeysAsync(
        UnderstudyJobConfiguration configuration,
        string? eventStore,
        string? @namespace,
        DateTimeOffset takenAt,
        string runPrefix,
        IReadOnlyList<VaultSecret> secrets,
        CancellationToken cancellationToken)
    {
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(new
        {
            version = 1,
            eventStore,
            @namespace,
            takenAt,
            secrets = secrets.Select(secret => new { path = secret.Path, data = secret.Data })
        });

        try
        {
            return await WriteAsync(configuration, eventStore, @namespace, takenAt, runPrefix, BackupType.Keys, KeysFile, plaintext, cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    async Task<BackupManifest> WriteAsync(
        UnderstudyJobConfiguration configuration,
        string? eventStore,
        string? @namespace,
        DateTimeOffset takenAt,
        string runPrefix,
        BackupType type,
        string file,
        byte[] plaintext,
        CancellationToken cancellationToken)
    {
        var encrypted = KeyEncryptor.Encrypt(plaintext, certificate);
        var checksum = Convert.ToHexStringLower(SHA256.HashData(encrypted));
        var key = runPrefix + file;
        try
        {
            await using (var content = new MemoryStream(encrypted))
            {
                await storage.PutAsync(key, content, cancellationToken);
            }

            var entry = new ManifestEntry(type, null, file, encrypted.Length, checksum);
            var manifest = new BackupManifest(BackupManifest.CurrentSchemaVersion, configuration.Production, eventStore, @namespace, takenAt, configuration.ChronicleVersion, configuration.Retention, [entry]);
            await using var json = new MemoryStream(manifest.ToJson());
            await storage.PutAsync(BackupLayout.ManifestKey(runPrefix), json, cancellationToken);
            return manifest;
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }
    }

    sealed record KeyBackupRun(UnderstudyJobConfiguration Configuration, DateTimeOffset TakenAt);

    sealed class NamespaceBackups
    {
        public HashSet<string> Covered { get; } = new(StringComparer.Ordinal);

        public List<PlannedKeys> Empty { get; } = [];

        public List<BackupManifest> Taken { get; } = [];

        public List<BackupFailure> Failed { get; } = [];

        public bool FoundKeys { get; set; }
    }
}
