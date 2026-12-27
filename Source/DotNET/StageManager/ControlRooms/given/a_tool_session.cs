// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Cratis.Showrunner.StageManager.ControlRooms.given;

public class a_tool_session : IControlRoomToolSession
{
    readonly Channel<(string, byte[])> _output = Channel.CreateUnbounded<(string, byte[])>();

    public List<byte[]> Written { get; } = [];

    public (int Rows, int Columns) Size { get; private set; }

    public bool Disposed { get; private set; }

    public void Say(string stream, string text) => _output.Writer.TryWrite((stream, System.Text.Encoding.UTF8.GetBytes(text)));

    public async IAsyncEnumerable<(string Stream, byte[] Data)> Output([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _output.Reader.ReadAllAsync(cancellationToken))
        {
            yield return item;
        }
    }

    public Task Write(byte[] data, CancellationToken cancellationToken)
    {
        Written.Add(data);
        return Task.CompletedTask;
    }

    public Task Resize(int rows, int columns, CancellationToken cancellationToken)
    {
        Size = (rows, columns);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
#endif
