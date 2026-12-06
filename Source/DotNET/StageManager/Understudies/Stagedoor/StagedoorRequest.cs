// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// What Direct asks of an Understudy: a file of a backup.
/// </summary>
/// <param name="Id">The request, which names where the file is sent.</param>
/// <param name="BackupId">The backup.</param>
/// <param name="File">The file in the backup.</param>
public record StagedoorRequest(string Id, string BackupId, string File);
