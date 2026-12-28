// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Opens an interactive channel to a tool in an environment, such as kubectl, the Chronicle CLI, mongosh, an exec or a followed log, under a grant. The tool runs in a
/// pod of the environment with credentials minted from the grant, so the system it touches enforces the grant too.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="Environment">The environment.</param>
/// <param name="Tool">kubectl, chronicle, mongosh, exec or logs.</param>
/// <param name="Target">What it works on: the namespace for kubectl, <c>namespace/pod</c> for exec and logs.</param>
/// <param name="Write">Whether the session may write. Read is the default.</param>
/// <param name="Command">The command, for a tool that runs one, such as the arguments of the Chronicle CLI. Empty for an interactive shell.</param>
/// <param name="Session">The session the channel belongs to.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record OpenChannel(string GrantId, string Environment, string Tool, string Target, bool Write, IEnumerable<string>? Command, string Session)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="hub">The <see cref="ControlRoomChannelHub"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>The id of the channel, or why it was not opened.</returns>
    public async Task<ControlRoomChannelOpened> Handle(ControlRoomChannelHub hub, ControlRoomOperator operators)
    {
        var request = new ControlRoomChannelRequest(operators.Subject, GrantId, Tool, Target) { Write = Write, Command = Command?.ToList(), Actor = operators.Agent, Session = Session ?? string.Empty };
        var (channelId, errorCode) = await hub.Open(request, operators.Subject, Environment, CancellationToken.None);
        return new(channelId.Length > 0, channelId, errorCode);
    }
}

/// <summary>
/// What opening a channel came to.
/// </summary>
/// <param name="Succeeded">Whether it opened.</param>
/// <param name="ChannelId">The id of the channel.</param>
/// <param name="ErrorCode">The stable code of the refusal, or empty.</param>
public record ControlRoomChannelOpened(bool Succeeded, string ChannelId, string ErrorCode);

/// <summary>
/// Validates <see cref="OpenChannel"/>.
/// </summary>
public class OpenChannelValidator : CommandValidator<OpenChannel>
{
    static readonly string[] _tools = ["kubectl", "chronicle", "mongosh", "exec", "logs"];

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenChannelValidator"/> class.
    /// </summary>
    /// <param name="grant">The grant.</param>
    public OpenChannelValidator([LookUpBy(nameof(OpenChannel.GrantId))] ControlRoomGrantView? grant)
    {
        RuleFor(c => c.GrantId).Must(_ => grant?.State == ControlRoomGrantKinds.Active).WithMessage("The grant is not active.");
        RuleFor(c => c.Environment).Must(_ => grant is null || grant.Environment == _).WithMessage("The grant is for another environment.");
        RuleFor(c => c.Tool).Must(_ => _tools.Contains(_, StringComparer.Ordinal)).WithMessage("The tool is kubectl, chronicle, mongosh, exec or logs.");
    }
}

/// <summary>
/// Writes to the standard input of a channel.
/// </summary>
/// <param name="ChannelId">The channel.</param>
/// <param name="Data">The text to write.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record WriteToChannel(string ChannelId, string Data)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="hub">The <see cref="ControlRoomChannelHub"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>Whether the channel was open and is the person's.</returns>
    public async Task<bool> Handle(ControlRoomChannelHub hub, ControlRoomOperator operators)
    {
        var channel = hub.Find(ChannelId, operators.Subject);
        if (channel is null)
        {
            return false;
        }

        await channel.Write(System.Text.Encoding.UTF8.GetBytes(Data ?? string.Empty));
        return true;
    }
}

/// <summary>
/// Resizes the terminal of a channel.
/// </summary>
/// <param name="ChannelId">The channel.</param>
/// <param name="Rows">The rows.</param>
/// <param name="Columns">The columns.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record ResizeChannel(string ChannelId, int Rows, int Columns)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="hub">The <see cref="ControlRoomChannelHub"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>Whether the channel was open and is the person's.</returns>
    public async Task<bool> Handle(ControlRoomChannelHub hub, ControlRoomOperator operators)
    {
        var channel = hub.Find(ChannelId, operators.Subject);
        if (channel is null)
        {
            return false;
        }

        await channel.Resize(Math.Clamp(Rows, 1, 500), Math.Clamp(Columns, 1, 1000));
        return true;
    }
}

/// <summary>
/// Closes a channel.
/// </summary>
/// <param name="ChannelId">The channel.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record CloseChannel(string ChannelId)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="hub">The <see cref="ControlRoomChannelHub"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>Awaitable task.</returns>
    public Task Handle(ControlRoomChannelHub hub, ControlRoomOperator operators) => hub.Close(ChannelId, operators.Subject);
}
