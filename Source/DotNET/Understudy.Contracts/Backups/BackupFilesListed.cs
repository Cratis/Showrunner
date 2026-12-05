// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Understudy.Contracts.Backups;

/// <summary>
/// Published beside <see cref="UnderstudyBackupTaken"/> with the files the run holds, which is what a download of one of them names. It is a fact of its own so a consumer
/// that does not care for downloads reads the run exactly as before.
/// </summary>
/// <param name="Production">The Production that was backed up.</param>
/// <param name="BackupId">The run.</param>
/// <param name="Files">The names of the files of the run, as its manifest lists them.</param>
[EventType]
[Public]
[Audience]
public record BackupFilesListed(ProductionName Production, BackupId BackupId, IEnumerable<string> Files);
