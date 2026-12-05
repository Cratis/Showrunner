// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Where the archives of the rolling backup script that preceded the Understudy are, so the Understudy can copy them into its own layout once.
/// </summary>
public class UnderstudyLegacyImport
{
    /// <summary>
    /// Gets or sets the storage that holds the archives. It is only read.
    /// </summary>
    [Description("The storage that holds the archives of the rolling backup script, as {scope}/{year}/hour-HH.tgz and its siblings. It is only read: nothing in it is changed or deleted. A Volume is mounted read-only.")]
    public UnderstudyStorage Storage { get; set; } = new();

    /// <summary>
    /// Gets or sets the groups the import job runs with, besides its own.
    /// </summary>
    [Description("Group ids the import job is added to, so it can read archives a script left readable to a group only, such as 1001 for the restore group of the rolling backup script. The job still runs as a non-root user and mounts the archives read-only.")]
    public IList<long> SupplementalGroups { get; set; } = [];
}
