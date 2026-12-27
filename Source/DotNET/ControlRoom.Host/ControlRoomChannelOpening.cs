// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// What came of asking an environment to open a channel.
/// </summary>
/// <param name="Channel">The channel, or null when it was not opened.</param>
/// <param name="ErrorCode">Why not: <c>not-connected</c>, <c>timeout</c>, or the environment's own refusal such as <c>capability-not-granted</c>. Empty when it was opened.</param>
public record ControlRoomChannelOpening(IControlRoomChannel? Channel, string ErrorCode);
