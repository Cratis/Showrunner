// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Connections;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// <see cref="IUnderstudyInbox"/> over the Chronicle client: it reads the requests from the inbox sequence the Chronicle's link delivers them into.
/// </summary>
[Singleton]
public class ChronicleUnderstudyInbox : IUnderstudyInbox
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PendingDownload>> ReadAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, long after, CancellationToken cancellationToken)
    {
        using var client = new ChronicleClient(new ChronicleOptions(new ChronicleConnectionString(connectionString)));
        var store = await client.GetEventStore(eventStore, @namespace);
        var sequence = store.GetEventSequence(new EventSequenceId(inboxSequence));
        var type = store.EventTypes.GetEventTypeFor(typeof(BackupDownloadRequested));
        var events = await sequence.GetFromSequenceNumber(new EventSequenceNumber((ulong)(after + 1)), filterEventTypes: [type]);
        var found = events.ToList();
        return
        [
            .. found
                .Where(appended => appended.Content is BackupDownloadRequested)
                .Select(appended => new PendingDownload((long)appended.Context.SequenceNumber.Value, (BackupDownloadRequested)appended.Content))
                .OrderBy(pending => pending.Sequence)
        ];
    }

    /// <inheritdoc/>
    public async Task<string?> ReadRecoveryCertificateAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, string production, CancellationToken cancellationToken)
    {
        using var client = new ChronicleClient(new ChronicleOptions(new ChronicleConnectionString(connectionString)));
        var store = await client.GetEventStore(eventStore, @namespace);
        var sequence = store.GetEventSequence(new EventSequenceId(inboxSequence));
        var type = store.EventTypes.GetEventTypeFor(typeof(RecoveryCertificatePublished));
        var events = await sequence.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: [type]);
        return events
            .Select(appended => appended.Content)
            .OfType<RecoveryCertificatePublished>()
            .LastOrDefault(published => string.Equals(published.Production.Value, production, StringComparison.Ordinal))?.Certificate;
    }
}
