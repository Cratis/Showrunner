// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Understudies.Discovery;
using Cratis.Showrunner.StageManager.Understudies.Import;
using Cratis.Showrunner.StageManager.Understudies.Keys;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.Jobs;

/// <summary>
/// Runs a backup job from its environment: the entry point of the Understudy image. It exits with <see cref="Succeeded"/> only when every scope was backed up,
/// so a failed backup fails the Kubernetes Job and is reported by the operator; it never ends in success with partial output.
/// </summary>
public static class UnderstudyJobRunner
{
    /// <summary>
    /// The exit code of a run that backed up everything it set out to.
    /// </summary>
    public const int Succeeded = 0;

    /// <summary>
    /// The exit code of a run in which a scope failed or the job could not do its work.
    /// </summary>
    public const int Failed = 1;

    /// <summary>
    /// The exit code of a key backup run that was refused because the bucket rules are not in place. Nothing was read from Vault.
    /// </summary>
    public const int Refused = 2;

    /// <summary>
    /// The exit code of a key backup run in which Vault rejected the backup token.
    /// </summary>
    public const int VaultAccessDenied = 3;

    /// <summary>
    /// Runs the job.
    /// </summary>
    /// <param name="kind">What to do, one of <see cref="UnderstudyJobKinds"/>.</param>
    /// <param name="environment">The environment variables.</param>
    /// <param name="loggers">The logger factory.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="storages">The factory of object storage. The supported providers when none is given.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(
        string kind,
        IReadOnlyDictionary<string, string> environment,
        ILoggerFactory loggers,
        CancellationToken cancellationToken,
        IObjectStorageFactory? storages = null)
    {
        var logger = loggers.CreateLogger(typeof(UnderstudyJobRunner).FullName!);
        try
        {
            var configuration = UnderstudyJobConfiguration.FromJson(Required(environment, UnderstudyJobEnvironment.Configuration));
            var work = environment.GetValueOrDefault(UnderstudyJobEnvironment.WorkDirectory) ?? Path.GetTempPath();
            var factory = storages ?? new ObjectStorageFactory();

            switch (kind)
            {
                case UnderstudyJobKinds.Backup:
                    return await BackupAsync(configuration, environment, factory, ChronicleDirectoryOf(environment), work, loggers, cancellationToken);

                case UnderstudyJobKinds.Keys:
                case UnderstudyJobKinds.VaultSnapshot:
                    return await KeysAsync(kind, configuration, environment, factory, ChronicleDirectoryOf(environment), loggers, cancellationToken);

                case UnderstudyJobKinds.ImportLegacy:
                    return await ImportLegacyAsync(configuration, environment, factory, work, loggers, cancellationToken);

                default:
                    logger.JobKindNotSupported(kind);
                    return Failed;
            }
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.JobFailed(kind, exception.GetType().Name, "An operation was cancelled or timed out.");
            return Failed;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the type and the message of the exception are logged; neither holds a connection string or a key.
            logger.JobFailed(kind, exception.GetType().Name, exception.Message);
            return Failed;
        }
    }

    /// <summary>
    /// Builds the settings of a bucket from its spec and the credentials in the environment.
    /// </summary>
    /// <param name="spec">The spec of the storage.</param>
    /// <param name="prefix">The prefix of the variables that carry the credentials.</param>
    /// <param name="environment">The environment variables.</param>
    /// <returns>The settings.</returns>
    public static ObjectStorageSettings SettingsOf(UnderstudyStorage spec, string prefix, IReadOnlyDictionary<string, string> environment) =>
        SettingsOf(spec, prefix, environment, UnderstudyJobEnvironment.VolumePath);

    /// <summary>
    /// Builds the settings of a bucket from its spec and the credentials in the environment, with the directory a volume is mounted at.
    /// </summary>
    /// <param name="spec">The spec of the storage.</param>
    /// <param name="prefix">The prefix of the variables that carry the credentials.</param>
    /// <param name="environment">The environment variables.</param>
    /// <param name="volumePath">Where a volume provider is mounted.</param>
    /// <returns>The settings.</returns>
    public static ObjectStorageSettings SettingsOf(UnderstudyStorage spec, string prefix, IReadOnlyDictionary<string, string> environment, string volumePath) => new()
    {
        Provider = spec.Provider,
        Endpoint = spec.Endpoint,
        Region = spec.Region,
        Bucket = spec.Bucket,
        PathStyle = spec.PathStyle,
        BlobServiceUrl = spec.BlobServiceUrl,
        Prefix = spec.Prefix,
        VolumePath = volumePath,
        AccessKey = environment.GetValueOrDefault(prefix + UnderstudyJobEnvironment.AccessKey) ?? string.Empty,
        SecretKey = environment.GetValueOrDefault(prefix + UnderstudyJobEnvironment.SecretKey) ?? string.Empty,
        AccountName = environment.GetValueOrDefault(prefix + UnderstudyJobEnvironment.AccountName) ?? string.Empty,
        AccountKey = environment.GetValueOrDefault(prefix + UnderstudyJobEnvironment.AccountKey) ?? string.Empty
    };

    /// <summary>
    /// Gets the exit code that tells the operator how a key backup ended.
    /// </summary>
    /// <param name="result">The result of the key backup.</param>
    /// <returns>The exit code. A refused bucket comes first, then a refused Vault token, then any other failure.</returns>
    internal static int KeyBackupExitCode(KeyBackupResult result)
    {
        if (result.Refused)
        {
            return Refused;
        }

        if (result.Failed.Any(failure => failure.VaultAccessDenied))
        {
            return VaultAccessDenied;
        }

        return result.Succeeded ? Succeeded : Failed;
    }

    static ChronicleDirectory ChronicleDirectoryOf(IReadOnlyDictionary<string, string> environment) =>
        new(Required(environment, UnderstudyJobEnvironment.ChronicleConnection));

    static async Task<int> ImportLegacyAsync(
        UnderstudyJobConfiguration configuration,
        IReadOnlyDictionary<string, string> environment,
        IObjectStorageFactory factory,
        string work,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var legacySpec = configuration.LegacyStorage ?? throw new InvalidOperationException("The job has no legacy storage to import from.");
        var legacy = factory.Create(SettingsOf(legacySpec, UnderstudyJobEnvironment.LegacyStoragePrefix, environment, UnderstudyJobEnvironment.LegacyVolumePath));
        var destination = factory.Create(SettingsOf(configuration.Storage, UnderstudyJobEnvironment.StoragePrefix, environment));
        try
        {
            var importer = new LegacyBackupImporter(legacy, destination, work, TimeProvider.System, loggers.CreateLogger<LegacyBackupImporter>());
            var report = await importer.ImportAsync(configuration.Production, configuration.DatabasePrefix, configuration.Retention, cancellationToken);
            return report.Succeeded ? Succeeded : Failed;
        }
        finally
        {
            (legacy as IDisposable)?.Dispose();
            (destination as IDisposable)?.Dispose();
        }
    }

    static string Required(IReadOnlyDictionary<string, string> environment, string name) =>
        environment.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value)
            ? value
            : throw new InvalidOperationException($"The environment variable {name} is not set.");

    static async Task<int> BackupAsync(
        UnderstudyJobConfiguration configuration,
        IReadOnlyDictionary<string, string> environment,
        IObjectStorageFactory factory,
        IChronicleDirectory directory,
        string work,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var connection = Required(environment, UnderstudyJobEnvironment.MongoDBConnection);
        var storage = factory.Create(SettingsOf(configuration.Storage, UnderstudyJobEnvironment.StoragePrefix, environment));
        try
        {
            var job = new DataBackupJob(
                storage,
                directory,
                new MongoDatabaseCatalog(connection),
                new MongoDumpTool(connection, work),
                TimeProvider.System,
                work,
                loggers.CreateLogger<DataBackupJob>());
            return (await job.RunAsync(configuration, cancellationToken)).Succeeded ? Succeeded : Failed;
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }

    static async Task<int> KeysAsync(
        string kind,
        UnderstudyJobConfiguration configuration,
        IReadOnlyDictionary<string, string> environment,
        IObjectStorageFactory factory,
        IChronicleDirectory directory,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var spec = configuration.KeysStorage ?? throw new InvalidOperationException("The job has no keys bucket.");
        using var certificate = KeyEncryptor.CertificateFromPem(Required(environment, UnderstudyJobEnvironment.KeysCertificate));
        using var bundle = environment.TryGetValue(UnderstudyJobEnvironment.VaultCaBundle, out var bundlePath)
            ? VaultCaBundle.FromPem(await File.ReadAllTextAsync(bundlePath, cancellationToken))
            : null;
        using var vault = VaultHttpKeyReader.Connect(new Uri(configuration.VaultAddress), Required(environment, UnderstudyJobEnvironment.VaultToken), bundle);
        var storage = factory.Create(SettingsOf(spec, UnderstudyJobEnvironment.KeysStoragePrefix, environment));
        try
        {
            var job = new KeyBackupJob(storage, directory, vault, certificate, TimeProvider.System, loggers.CreateLogger<KeyBackupJob>());
            var result = kind == UnderstudyJobKinds.VaultSnapshot
                ? await job.SnapshotAsync(configuration, cancellationToken)
                : await job.RunAsync(configuration, cancellationToken);
            return KeyBackupExitCode(result);
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }
}
