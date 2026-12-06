// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Answers the files Cratis Direct is waiting for. The Understudy asks Direct what it is waiting for, over its own signed request, and sends each file the manifest of a backup
/// lists to the request it answers. Direct never connects in, and a request for a file no backup of this Understudy lists is refused.
/// </summary>
/// <param name="reconciler">The reconciler, which reads the storage the Understudy writes to.</param>
/// <param name="identities">The identities.</param>
/// <param name="gateway">The gateway.</param>
/// <param name="storages">The factory of object storage.</param>
/// <param name="reporter">The reporter.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class StagedoorDownloads(
    UnderstudyReconciler reconciler,
    IStagedoorIdentities identities,
    IStagedoorGateway gateway,
    IObjectStorageFactory storages,
    UnderstudyReporter reporter,
    TimeProvider time,
    ILogger<StagedoorDownloads> logger)
{
    /// <summary>
    /// Answers what Direct is waiting for.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of files sent.</returns>
    public async Task<int> ServeAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting?.Stagedoor is null || await identities.GetAsync(understudy, cancellationToken) is not { } identity)
        {
            return 0;
        }

        IReadOnlyList<StagedoorRequest> requests;
        try
        {
            requests = await gateway.ReadRequestsAsync(identity, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.StagedoorUnreachable(understudy.Metadata.Name, exception.GetType().Name);
            return 0;
        }

        if (requests.Count == 0)
        {
            return 0;
        }

        var @namespace = understudy.Metadata.NamespaceProperty;
        var settings = await reconciler.SettingsAsync(@namespace, understudy.Spec.Storage, cancellationToken);
        if (settings.Settings is null)
        {
            return 0;
        }

        var name = understudy.Spec.NameOfProduction();
        var storage = storages.Create(settings.Settings);
        try
        {
            var catalog = await new BackupCatalog(storage).ListAsync(name, understudy.Spec.ToRetentionPolicy(), time.GetUtcNow(), cancellationToken);
            var sent = 0;
            foreach (var request in requests)
            {
                if (await SendAsync(identity, storage, catalog, request, cancellationToken))
                {
                    sent++;
                    await reporter.BackupDownloadedAsync(understudy, name, request.BackupId, request.File, request.Id, time.GetUtcNow(), cancellationToken);
                }
            }

            return sent;
        }
        finally
        {
            (storage as IDisposable)?.Dispose();
        }
    }

    async Task<bool> SendAsync(Cratis.Showrunner.Stagedoor.Client.StoredIdentity identity, IObjectStorage storage, IReadOnlyList<CatalogEntry> catalog, StagedoorRequest request, CancellationToken cancellationToken)
    {
        var entry = catalog.FirstOrDefault(candidate => UnderstudyReporter.BackupIdOf(candidate) == request.BackupId);
        var file = entry?.Manifest.Entries.FirstOrDefault(item => string.Equals(item.File, request.File, StringComparison.Ordinal));
        try
        {
            await using var content = entry is null || file is null ? null : await storage.OpenReadAsync(entry.RunPrefix + file.File, cancellationToken);
            if (content is null || file is null)
            {
                logger.StagedoorRequestRefused(request.Id);
                await gateway.RefuseAsync(identity, request.Id, cancellationToken);
                return false;
            }

            await gateway.UploadAsync(identity, request.Id, content, file.SizeBytes, file.Sha256, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            // Only the kind of failure is logged. Direct asks again with a new request if it still wants the file.
            logger.StagedoorUnreachable(request.Id, exception.GetType().Name);
            return false;
        }
    }
}
