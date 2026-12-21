// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Storage;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// Answers the requests the operator makes for a file of a backup. The Understudy reads the requests from the inbox of the Chronicle it backs up, checks each one, and
/// sends the file to the address in it over a connection it opens itself. The operator reaches into nothing, and a request that does not hold up is ignored.
/// </summary>
/// <remarks>
/// A request is answered only when it is for this Understudy's Production, has not expired, names an HTTPS address on the one host the Understudy was told it may send
/// to, and names a file the manifest of that backup lists. The file is sent as stored, with the checksum from the manifest, so the receiver can tell damage in the bucket
/// or on the way from a good copy. Nothing about the file's content is read, logged or published.
/// </remarks>
/// <param name="reconciler">The reconciler, which reads the storage the Understudy writes to.</param>
/// <param name="cluster">The cluster.</param>
/// <param name="inbox">Reads the requests.</param>
/// <param name="storages">The factory of object storage.</param>
/// <param name="uploader">Sends a file.</param>
/// <param name="reporter">The reporter.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class BackupDownloads(
    UnderstudyReconciler reconciler,
    IUnderstudyCluster cluster,
    IUnderstudyInbox inbox,
    IObjectStorageFactory storages,
    IBackupUploader uploader,
    UnderstudyReporter reporter,
    TimeProvider time,
    ILogger<BackupDownloads> logger)
{
    /// <summary>
    /// Gets whether a request is one this Understudy answers.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="production">The name of the Production the Understudy backs up.</param>
    /// <param name="transferHost">The one host files may be sent to.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The address to send to, or null when the request does not hold up.</returns>
    public static Uri? AddressOf(BackupDownloadRequested request, string production, string transferHost, DateTimeOffset now)
    {
        if (request.ExpiresAt <= now || !string.Equals(request.Production.Value, production, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(transferHost))
        {
            return null;
        }

        return Uri.TryCreate(request.Endpoint, UriKind.Absolute, out var address) &&
            address.Scheme == Uri.UriSchemeHttps &&
            string.IsNullOrEmpty(address.UserInfo) &&
            string.Equals(address.IdnHost, transferHost, StringComparison.OrdinalIgnoreCase)
                ? address
                : null;
    }

    /// <summary>
    /// Gets whether a backup may be sent to a destination: it is of an event store the destination's product owns. A backup of no event store, such as a cluster
    /// database, belongs to the default destination only.
    /// </summary>
    /// <param name="reporting">The reporting of the Understudy.</param>
    /// <param name="destination">The destination the request came from.</param>
    /// <param name="entry">The backup.</param>
    /// <returns>True when the destination may be sent the backup.</returns>
    public static bool Owns(UnderstudyReporting reporting, ReportDestination destination, CatalogEntry entry)
    {
        var eventStore = entry.Manifest.EventStore;
        var routed = reporting.Routes.FirstOrDefault(route => string.Equals(route.EventStore, destination.EventStore, StringComparison.Ordinal) && route.EventStores.Contains(eventStore ?? string.Empty, StringComparer.Ordinal));
        if (routed is not null)
        {
            return true;
        }

        // Not a route's: the default destination owns what no route claims.
        var claimedByARoute = !string.IsNullOrEmpty(eventStore) && reporting.Routes.ToList().Exists(route => route.EventStores.Contains(eventStore, StringComparer.Ordinal));
        return !claimedByARoute && string.Equals(destination.EventStore, reporting.EventStore, StringComparison.Ordinal) && string.Equals(destination.InboxSequence, reporting.InboxSequence, StringComparison.Ordinal);
    }

    /// <summary>
    /// Answers the requests waiting for an Understudy, in the inbox of every destination that reads them.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of files sent.</returns>
    public async Task<int> ServeAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting is not { } reporting)
        {
            return 0;
        }

        var destinations = reporting.All().Where(destination => destination.InboxSequence.Length > 0 && destination.TransferHost.Length > 0).ToList();
        if (destinations.Count == 0)
        {
            return 0;
        }

        var @namespace = understudy.Metadata.NamespaceProperty;
        var production = understudy.Spec.Target?.ToProduction(@namespace) ?? await cluster.GetProductionAsync(@namespace, understudy.Spec.ProductionRef, cancellationToken);
        if (production is null ||
            OperatorConnection.SecretNameOf(understudy, production) is not { } secret ||
            await cluster.GetSecretValueAsync(@namespace, secret, ProductionSecretReference.DefaultKey, cancellationToken) is not { Length: > 0 } connection)
        {
            return 0;
        }

        understudy.Status ??= new();
        var settings = await reconciler.SettingsAsync(@namespace, understudy.Spec.Storage, cancellationToken);
        if (settings.Settings is null)
        {
            return 0;
        }

        var name = understudy.Spec.NameOfProduction();
        var storage = storages.Create(settings.Settings);
        try
        {
            var sent = 0;
            var changed = false;
            IReadOnlyList<CatalogEntry>? catalog = null;
            foreach (var destination in destinations)
            {
                var after = CursorOf(understudy.Status, reporting, destination);
                var pending = await inbox.ReadAsync(connection, destination.EventStore, destination.Namespace, destination.InboxSequence, after, cancellationToken);
                foreach (var download in pending)
                {
                    var now = time.GetUtcNow();
                    if (AddressOf(download.Request, name, destination.TransferHost, now) is not { } address)
                    {
                        logger.DownloadIgnored(name, download.Sequence);
                    }
                    else
                    {
                        catalog ??= await new BackupCatalog(storage).ListAsync(name, understudy.Spec.ToRetentionPolicy(production.Spec), now, cancellationToken);
                        if (await SendAsync(storage, catalog, download.Request, reporting, destination, address, cancellationToken))
                        {
                            sent++;
                            await reporter.BackupDownloadedAsync(understudy, name, download.Request.BackupId.Value, download.Request.File, download.Request.TransferId, time.GetUtcNow(), cancellationToken);
                        }
                    }

                    // A request is answered once, whatever came of it: Direct asks again with a new transfer, and a stale one would only be refused.
                    Advance(understudy.Status, reporting, destination, download.Sequence);
                    changed = true;
                }
            }

            if (changed)
            {
                await cluster.UpdateStatusAsync(understudy, cancellationToken);
            }

            return sent;
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }

    static bool IsDefault(UnderstudyReporting reporting, ReportDestination destination) =>
        string.Equals(destination.EventStore, reporting.EventStore, StringComparison.Ordinal) &&
        string.Equals(destination.InboxSequence, reporting.InboxSequence, StringComparison.Ordinal);

    static long CursorOf(UnderstudyStatus status, UnderstudyReporting reporting, ReportDestination destination)
    {
        if (IsDefault(reporting, destination))
        {
            return status.LastRequestSequence;
        }

        return status.LastRequestSequences.TryGetValue(destination.EventStore, out var last) ? last : 0;
    }

    static void Advance(UnderstudyStatus status, UnderstudyReporting reporting, ReportDestination destination, long sequence)
    {
        if (IsDefault(reporting, destination))
        {
            status.LastRequestSequence = sequence;
        }
        else
        {
            status.LastRequestSequences[destination.EventStore] = sequence;
        }
    }

    async Task<bool> SendAsync(IObjectStorage storage, IReadOnlyList<CatalogEntry> catalog, BackupDownloadRequested request, UnderstudyReporting reporting, ReportDestination destination, Uri address, CancellationToken cancellationToken)
    {
        var entry = catalog.FirstOrDefault(candidate => UnderstudyReporter.BackupIdOf(candidate) == request.BackupId.Value);
        if (entry is not null && !Owns(reporting, destination, entry))
        {
            // A product may only be sent what its own event stores hold. Its request cannot name another product's backup.
            entry = null;
        }

        var file = entry?.Manifest.Entries.FirstOrDefault(item => string.Equals(item.File, request.File, StringComparison.Ordinal));
        if (entry is null || file is null)
        {
            logger.DownloadNotInTheCatalog(request.Production.Value);
            return false;
        }

        try
        {
            await using var content = await storage.OpenReadAsync(entry.RunPrefix + file.File, cancellationToken);
            if (content is null)
            {
                logger.DownloadNotInTheCatalog(request.Production.Value);
                return false;
            }

            await uploader.UploadAsync(address, content, file.SizeBytes, file.Sha256, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the kind of failure is logged: the address is a capability.
            logger.DownloadFailed(request.Production.Value, exception.GetType().Name);
            return false;
        }
    }
}
