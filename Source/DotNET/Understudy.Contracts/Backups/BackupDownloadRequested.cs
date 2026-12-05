// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Understudy.Contracts.Backups;

/// <summary>
/// Published to a Production's Understudy when someone asked the operator for a file of a backup. The Understudy answers by streaming the file to <paramref name="Endpoint"/>
/// over a connection it opens itself, so the operator never needs a route into the cluster and never holds the file.
/// </summary>
/// <remarks>
/// <paramref name="TransferId"/> is a single-use, short-lived capability: whoever presents it before <paramref name="ExpiresAt"/> may send the one file it was made for,
/// and nothing else. Once used or expired it is inert, which is why it may be part of an event.
/// </remarks>
/// <param name="Production">The Production the backup belongs to.</param>
/// <param name="BackupId">The backup the file is of.</param>
/// <param name="File">The file of the backup, as named in its manifest.</param>
/// <param name="TransferId">The capability to send the file.</param>
/// <param name="Endpoint">Where to send it: an HTTPS address of the operator.</param>
/// <param name="ExpiresAt">When the capability stops working.</param>
[EventType]
[Public]
[Audience]
public record BackupDownloadRequested(ProductionName Production, BackupId BackupId, string File, string TransferId, string Endpoint, DateTimeOffset ExpiresAt);
