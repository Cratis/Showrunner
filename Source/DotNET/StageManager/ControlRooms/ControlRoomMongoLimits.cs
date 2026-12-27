// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Checks a write to MongoDB against the limits a grant puts on <c>mongo.write</c>: the collections, the operations, and the most documents it may affect.
/// The role the user has already limits it to the granted databases; this is the part a role cannot say.
/// </summary>
public static class ControlRoomMongoLimits
{
    static readonly string[] _defaultOperations = ["update", "insert"];

    /// <summary>
    /// Checks one write.
    /// </summary>
    /// <param name="limits">The limits of the grant, or null for the defaults.</param>
    /// <param name="operation">The operation: update, insert or delete.</param>
    /// <param name="collection">The collection, as <c>database.collection</c>.</param>
    /// <param name="affected">How many documents it affects, or would affect when it is a dry run.</param>
    /// <returns>The error code of the refusal, or empty when it is allowed.</returns>
    public static string Check(ControlRoomGrantLimits? limits, string operation, string collection, int affected)
    {
        var operations = limits?.Operations is { Count: > 0 } named ? named : _defaultOperations;
        if (!operations.Contains(operation, StringComparer.OrdinalIgnoreCase))
        {
            return ControlRoomErrors.LimitExceeded;
        }

        if (limits?.Collections is { Count: > 0 } collections && !collections.Contains(collection, StringComparer.Ordinal))
        {
            return ControlRoomErrors.TargetNotGranted;
        }

        return limits is { MaximumDocuments: > 0 } && affected > limits.MaximumDocuments ? ControlRoomErrors.LimitExceeded : string.Empty;
    }
}
