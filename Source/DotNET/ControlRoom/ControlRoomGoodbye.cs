// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What an environment says before it closes the tunnel on purpose. The control plane does not raise a silent installation for a gap it was told about.
/// </summary>
/// <param name="Reason">Why, such as <c>restarting</c>.</param>
/// <param name="ExpectedAwaySeconds">How long the environment expects to be gone. The control plane treats a gap longer than this as silence.</param>
public record ControlRoomGoodbye(string Reason, int ExpectedAwaySeconds);
