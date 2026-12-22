// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Operator configuration for ControlRoom reconciliation and tunnels. The Helm chart sets <c>ControlRoom__Enabled</c> from <c>controlRoom.enabled</c>.
/// </summary>
/// <param name="Enabled">Whether this operator activates ControlRooms. Off unless explicitly enabled.</param>
public sealed record ControlRoomSettings(bool Enabled)
{
    /// <summary>
    /// Reads the operator's configuration. Missing or invalid values leave ControlRooms disabled.
    /// </summary>
    /// <param name="configuration">The operator configuration.</param>
    /// <returns>The settings.</returns>
    public static ControlRoomSettings From(IConfiguration configuration) =>
        new(bool.TryParse(configuration["ControlRoom:Enabled"], out var enabled) && enabled);
}
