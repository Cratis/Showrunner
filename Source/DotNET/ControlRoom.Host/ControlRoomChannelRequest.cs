// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// What the control plane asks to open: an interactive channel to a tool in an environment.
/// </summary>
/// <param name="Subject">The person it is done for.</param>
/// <param name="GrantId">The grant it runs under.</param>
/// <param name="Tool">The tool: <c>kubectl</c>, <c>chronicle</c>, <c>mongosh</c>, <c>exec</c> or <c>logs</c>.</param>
/// <param name="Target">What the channel works on.</param>
public record ControlRoomChannelRequest(string Subject, string GrantId, string Tool, string Target)
{
    /// <summary>Gets a value indicating whether the session may write.</summary>
    public bool Write { get; init; }

    /// <summary>Gets the command to run, for a tool that runs one command, such as the Chronicle CLI.</summary>
    public IReadOnlyList<string>? Command { get; init; }

    /// <summary>Gets the rows of the terminal.</summary>
    public int Rows { get; init; } = 24;

    /// <summary>Gets the columns of the terminal.</summary>
    public int Columns { get; init; } = 80;

    /// <summary>Gets the agent or harness acting.</summary>
    public string Actor { get; init; } = string.Empty;

    /// <summary>Gets the id of the session.</summary>
    public string Session { get; init; } = string.Empty;

    /// <summary>Gets how long the environment may take to open it.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
}
