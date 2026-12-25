// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Whether the operator takes part in control rooms, and how far one may reach. Off until the installation turns it on, because a control room lets its
/// control plane restart workloads.
/// </summary>
/// <param name="Enabled">Whether control rooms are enrolled and their tunnels kept open.</param>
/// <param name="OperatorNamespace">The namespace the operator itself runs in. A control room declared there is the installation's own and may name other namespaces.</param>
/// <param name="CrossNamespace">Whether a control room declared outside the operator's namespace may name namespaces other than its own.</param>
public record ControlRoomOptions(bool Enabled, string OperatorNamespace = "", bool CrossNamespace = false)
{
    /// <summary>
    /// The setting that turns control rooms on.
    /// </summary>
    public const string EnabledKey = "ControlRooms:Enabled";

    /// <summary>
    /// The setting that lets a control room outside the operator's namespace name namespaces other than its own.
    /// </summary>
    public const string CrossNamespaceKey = "ControlRooms:CrossNamespace";

    /// <summary>
    /// Reads the options from configuration.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The options.</returns>
    public static ControlRoomOptions From(IConfiguration configuration) =>
        new(configuration.GetValue<bool>(EnabledKey), configuration["POD_NAMESPACE"] ?? string.Empty, configuration.GetValue<bool>(CrossNamespaceKey));
}
