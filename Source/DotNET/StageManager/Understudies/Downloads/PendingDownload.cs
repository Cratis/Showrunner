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
