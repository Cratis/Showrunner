// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// What a channel wrote, in order.
/// </summary>
/// <param name="Sequence">The position of the chunk in the output.</param>
/// <param name="Stream">stdout, stderr, or end for the last chunk.</param>
/// <param name="Text">The text.</param>
/// <param name="Ended">Whether the channel ended with this chunk.</param>
/// <param name="ClosedWith">How it ended: empty for normally, otherwise the error code, such as <c>channel-closed</c> when its grant was revoked.</param>
public record ControlRoomChannelChunk(int Sequence, string Stream, string Text, bool Ended, string ClosedWith);
