// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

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
