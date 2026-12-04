// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// The outbox of an event store of a Chronicle: what the link to the operator carries.
/// </summary>
public interface IUnderstudyOutbox : IAsyncDisposable
{
    /// <summary>
    /// Appends a public event unless one was appended under the same key.
    /// </summary>
    /// <param name="eventSourceId">The event source the event is for.</param>
    /// <param name="payload">The event.</param>
    /// <param name="idempotencyKey">The key that makes appending it again harmless.</param>
    /// <param name="audience">The audience it is addressed to, or empty.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the event is in the outbox, or was already.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the outbox did not take the event.</exception>
    Task AppendOnceAsync(string eventSourceId, object payload, string idempotencyKey, string audience, CancellationToken cancellationToken);
}

/// <summary>
/// Opens the outbox of an event store.
/// </summary>
public interface IUnderstudyOutboxes
{
    /// <summary>
    /// Opens the outbox.
    /// </summary>
    /// <param name="connectionString">The connection string of the Chronicle. It carries credentials and is never logged.</param>
    /// <param name="eventStore">The event store.</param>
    /// <param name="namespace">The namespace.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outbox, which the caller disposes.</returns>
    Task<IUnderstudyOutbox> OpenAsync(string connectionString, string eventStore, string @namespace, CancellationToken cancellationToken);
}
