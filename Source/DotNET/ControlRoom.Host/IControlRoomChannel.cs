// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// An open interactive channel to a tool in an environment.
/// </summary>
public interface IControlRoomChannel : IAsyncDisposable
{
    /// <summary>
    /// Gets the id of the channel.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Gets how the channel ended: empty while it is open or when it ended normally, otherwise the error code, such as <c>channel-closed</c> when its grant was revoked.
    /// </summary>
    string ClosedWith { get; }

    /// <summary>
    /// Reads what the tool writes, until the channel ends.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The output.</returns>
    IAsyncEnumerable<ControlRoomChannelOutput> Output(CancellationToken cancellationToken);

    /// <summary>
    /// Writes to the standard input of the tool.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <returns>Awaitable task.</returns>
    ValueTask Write(ReadOnlyMemory<byte> data);

    /// <summary>
    /// Resizes the terminal.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="columns">The columns.</param>
    /// <returns>Awaitable task.</returns>
    ValueTask Resize(int rows, int columns);
}
