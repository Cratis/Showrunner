// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Whether this operator acts on <see cref="ControlRoom"/> resources. It is off unless the operator is told to, because a control room hands an outside
/// control plane the ability to restart workloads, and a resource that was only schema before must not start doing that on an upgrade.
/// </summary>
/// <param name="Enabled">Whether control rooms are enrolled and connected.</param>
public record ControlRoomOptions(bool Enabled)
{
    /// <summary>
    /// The configuration key that turns control rooms on, <c>ControlRooms:Enabled</c>, which is the environment variable <c>ControlRooms__Enabled</c>.
    /// </summary>
    public const string EnabledKey = "ControlRooms:Enabled";

    /// <summary>
    /// Reads the options from configuration.
    /// </summary>
    /// <param name="configuration">The <see cref="IConfiguration"/>.</param>
    /// <returns>The options.</returns>
    public static ControlRoomOptions From(IConfiguration configuration) => new(configuration.GetValue<bool>(EnabledKey));
}
