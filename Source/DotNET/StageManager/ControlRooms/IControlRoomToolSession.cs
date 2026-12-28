// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// A running session of a tool.
/// </summary>
public interface IControlRoomToolSession : IAsyncDisposable
{
    /// <summary>
    /// Reads what the tool writes, until it ends.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The output, as <c>stdout</c> or <c>stderr</c> and bytes.</returns>
    IAsyncEnumerable<(string Stream, byte[] Data)> Output(CancellationToken cancellationToken);

    /// <summary>
    /// Writes to the standard input of the tool.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task Write(byte[] data, CancellationToken cancellationToken);

    /// <summary>
    /// Resizes the terminal.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>Awaitable task.</returns>
    Task Resize(int rows, int columns, CancellationToken cancellationToken);
}
