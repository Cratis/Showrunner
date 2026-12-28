// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Bytes a tool wrote on a channel.
/// </summary>
/// <param name="Stream">Which stream: <c>stdout</c> or <c>stderr</c>.</param>
/// <param name="Data">The bytes.</param>
#pragma warning disable CA1819 // The data is raw bytes on the wire.
public record ControlRoomChannelOutput(string Stream, byte[] Data);
#pragma warning restore CA1819
