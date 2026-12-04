// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// A request for a file of a backup, with its place in the inbox it arrived in.
/// </summary>
/// <param name="Sequence">The sequence number in the inbox.</param>
/// <param name="Request">The request.</param>
public record PendingDownload(long Sequence, BackupDownloadRequested Request);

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
}

/// <summary>
/// Sends a file to the operator over a connection the Understudy opens itself.
/// </summary>
public interface IBackupUploader
{
    /// <summary>
    /// Sends the content to the address, which accepts it once.
    /// </summary>
    /// <param name="address">The address from the request.</param>
    /// <param name="content">The content.</param>
    /// <param name="length">The length of the content.</param>
    /// <param name="sha256">The SHA-256 of the content as lowercase hexadecimal, from the manifest, so the receiver can check what it got.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the receiver accepted the content.</returns>
    /// <exception cref="HttpRequestException">Thrown when the receiver refused it.</exception>
    Task UploadAsync(Uri address, Stream content, long length, string sha256, CancellationToken cancellationToken);
}
