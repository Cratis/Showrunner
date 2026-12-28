// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The payload of <see cref="TunnelFrameKind.Open"/>.
/// </summary>
/// <param name="Target">What the channel works on, such as <c>namespace/pod</c> for exec and logs, or the namespace for kubectl.</param>
/// <param name="Write">Whether the session may write. Read is the default, and write needs the write capability.</param>
/// <param name="Command">The command to run for a tool that runs one command, such as the arguments of the Chronicle CLI. Empty for an interactive shell.</param>
/// <param name="Rows">The rows of the terminal.</param>
/// <param name="Columns">The columns of the terminal.</param>
public record ControlRoomOpenChannel(string Target, bool Write = false, IReadOnlyList<string>? Command = null, int Rows = 24, int Columns = 80);
