// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The tool runner of an operator that has no tool pods: it says so, and the environment does not offer what needs them.
/// </summary>
public class UnavailableControlRoomToolRunner : IControlRoomToolRunner
{
    /// <inheritdoc/>
    public bool Available => false;

    /// <inheritdoc/>
    public Task<IControlRoomToolSession> Start(ControlRoom controlRoom, ControlRoomGrantResource grant, string tool, ControlRoomOpenChannel open, CancellationToken cancellationToken) =>
        throw new NotSupportedException("This operator has no tool pods, so it cannot open a channel.");
}
