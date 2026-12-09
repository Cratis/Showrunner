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
        if (understudy.Spec.Reporting?.Stagedoor is not { } stagedoor)
        {
            return 0;
        }

        var sent = await ServeAsync(understudy, stagedoor, null, cancellationToken);
        foreach (var route in stagedoor.Routes)
        {
            sent += await ServeAsync(understudy, stagedoor, route, cancellationToken);
        }

        return sent;
    }

    static string Describe(Exception exception) =>
        exception is HttpRequestException { StatusCode: { } status } ? $"{exception.GetType().Name} {(int)status}" : exception.GetType().Name;

    async Task<int> ServeAsync(Understudy understudy, UnderstudyStagedoor stagedoor, UnderstudyStagedoorRoute? route, CancellationToken cancellationToken)
    {
        var identity = route is null ? await identities.GetAsync(understudy, cancellationToken) : await identities.GetAsync(understudy, route, cancellationToken);
        if (identity is null)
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
            logger.StagedoorUnreachable(understudy.Metadata.Name, Describe(exception));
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
            // A request is answered from the manifest of the one backup it names: listing every backup of the Production takes longer than the file is waited for.
            var catalog = new BackupCatalog(storage);
            var sent = 0;
            foreach (var request in requests)
            {
                if (await SendAsync(stagedoor, route, identity, storage, catalog, name, request, cancellationToken))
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

    async Task<bool> SendAsync(UnderstudyStagedoor stagedoor, UnderstudyStagedoorRoute? route, Cratis.Showrunner.Stagedoor.Client.StoredIdentity identity, IObjectStorage storage, BackupCatalog catalog, string production, StagedoorRequest request, CancellationToken cancellationToken)
    {
        // A route may be given only the backups of its own event stores, and the default environment never those of a route.
        var entry = await catalog.FindAsync(production, request.BackupId, cancellationToken);
        entry = entry is not null && stagedoor.Owns(route, entry.Manifest.EventStore) ? entry : null;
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
            logger.StagedoorUnreachable(request.Id, Describe(exception));
            return false;
        }
    }
}
