// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// Reads the requests the operator sent to a Production's Understudy.
/// </summary>
public interface IUnderstudyInbox
{
    /// <summary>
    /// Reads the requests after a position, oldest first.
    /// </summary>
    /// <param name="connectionString">The connection string of the Chronicle. It carries credentials and is never logged.</param>
    /// <param name="eventStore">The event store.</param>
    /// <param name="namespace">The namespace.</param>
    /// <param name="inboxSequence">The event sequence the requests arrive in.</param>
    /// <param name="after">The sequence number already read; 0 for none.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The requests.</returns>
    Task<IReadOnlyList<PendingDownload>> ReadAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, long after, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the newest recovery certificate the operator published to an inbox.
    /// </summary>
    /// <param name="connectionString">The connection string of the Chronicle. It carries credentials and is never logged.</param>
    /// <param name="eventStore">The event store.</param>
    /// <param name="namespace">The namespace.</param>
    /// <param name="inboxSequence">The event sequence the operator's facts arrive in.</param>
    /// <param name="production">The name of the Production the certificate must be for.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The certificate as PEM, or null when none has arrived.</returns>
    Task<string?> ReadRecoveryCertificateAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, string production, CancellationToken cancellationToken);
}
