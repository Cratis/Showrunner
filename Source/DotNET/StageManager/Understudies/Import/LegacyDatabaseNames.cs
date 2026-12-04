// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Discovery;

namespace Cratis.Showrunner.StageManager.Understudies.Import;

/// <summary>
/// Works out what a database dump of the rolling script holds from the name of the database, which follows Chronicle's convention: <c>{Store}</c> are the read models
/// of the default namespace, <c>{Store}+{namespace}</c> those of another, <c>{Store}+es</c> the shared event store and <c>{Store}+es+{namespace}</c> its events.
/// Anything else is a declared database of the store.
/// </summary>
public static class LegacyDatabaseNames
{
    /// <summary>
    /// Classifies a database.
    /// </summary>
    /// <param name="database">The name of the database, without any prefix Chronicle was configured with.</param>
    /// <returns>What the database holds and which event store and namespace it belongs to.</returns>
    public static (BackupType Type, string? EventStore, string? Namespace) Classify(string database)
    {
        if (string.Equals(database, "chronicle+main", StringComparison.Ordinal))
        {
            return (BackupType.Cluster, null, null);
        }

        var parts = database.Split('+');
        return parts switch
        {
            [var store] => (BackupType.ReadModels, store, ChronicleDatabaseNames.DefaultNamespace),
            [var store, "es"] => (BackupType.EventStore, store, null),
            [var store, "es", var @namespace] => (BackupType.Events, store, @namespace),
            [var store, var @namespace] => (BackupType.ReadModels, store, @namespace),
            _ => (BackupType.Database, parts[0], null)
        };
    }
}
