// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The tools a channel can open, and the capability each one needs.
/// </summary>
public static class ControlRoomChannelTools
{
    /// <summary>kubectl in the tool pod.</summary>
    public const string Kubectl = "kubectl";

    /// <summary>The Chronicle CLI in the tool pod.</summary>
    public const string Chronicle = "chronicle";

    /// <summary>mongosh in the tool pod.</summary>
    public const string Mongosh = "mongosh";

    /// <summary>A command in a pod of the environment.</summary>
    public const string Exec = "exec";

    /// <summary>The log of a pod, followed.</summary>
    public const string Logs = "logs";

    /// <summary>Every tool.</summary>
    public static readonly IReadOnlyList<string> All = [Kubectl, Chronicle, Mongosh, Exec, Logs];

    /// <summary>
    /// Gets the capability a tool needs.
    /// </summary>
    /// <param name="tool">The tool.</param>
    /// <param name="write">Whether the session may write.</param>
    /// <returns>The capability name, or null when the tool is not known.</returns>
    public static string? Capability(string tool, bool write) => tool switch
    {
        Kubectl => write ? "k8s.write" : "k8s.read",
        Chronicle => write ? "chronicle.write" : "chronicle.read",
        Mongosh => write ? "mongo.write" : "mongo.read",
        Exec => "pods.exec",
        Logs => "pods.logs",
        _ => null
    };
}
