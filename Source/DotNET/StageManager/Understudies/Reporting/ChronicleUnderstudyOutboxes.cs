// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Connections;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// <see cref="IUnderstudyOutboxes"/> over the Chronicle client. The event types of the contracts are registered with the event store the first time it is opened,
/// which is how the client always makes the events it appends known.
/// </summary>
[Singleton]
public class ChronicleUnderstudyOutboxes : IUnderstudyOutboxes
{
    /// <inheritdoc/>
    public async Task<IUnderstudyOutbox> OpenAsync(string connectionString, string eventStore, string @namespace, CancellationToken cancellationToken)
    {
        ChronicleClient? client = null;
        try
        {
            client = new ChronicleClient(new ChronicleOptions(new ChronicleConnectionString(connectionString)), new DefaultClientArtifactsProvider(OutboxContractAssemblies.Instance));
            var store = await client.GetEventStore(eventStore, @namespace);
            var outbox = new Outbox(client, store.GetEventSequence(EventSequenceId.Outbox));
            client = null;
            return outbox;
        }
        finally
        {
            // Only reached with a client when opening failed; once the outbox owns it, it is the outbox that disposes it.
            client?.Dispose();
        }
    }

    sealed class Outbox(ChronicleClient client, IEventSequence sequence) : IUnderstudyOutbox
    {
        public async Task AppendOnceAsync(string eventSourceId, object payload, string idempotencyKey, string audience, CancellationToken cancellationToken)
        {
            using var routing = string.IsNullOrWhiteSpace(audience) ? null : EventTags.Audience(audience);
            var result = await sequence.AppendOnce(eventSourceId, payload, new IdempotencyKey(idempotencyKey));
            if (!result.IsSuccess && !result.WasAlreadyAppended)
            {
                throw new InvalidOperationException($"The outbox did not take {payload.GetType().Name}.");
            }
        }

        public ValueTask DisposeAsync()
        {
            client.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
