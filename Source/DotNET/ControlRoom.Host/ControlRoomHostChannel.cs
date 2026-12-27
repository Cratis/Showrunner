// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Threading.Channels;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// The control plane's end of one channel: what the tool writes arrives through <see cref="Receive"/>, and what the holder writes leaves as frames.
/// </summary>
/// <param name="id">The id of the channel.</param>
/// <param name="outbound">Where the frames for the environment are written.</param>
sealed class ControlRoomHostChannel(string id, ChannelWriter<TunnelFrame> outbound) : IControlRoomChannel
{
    const int MaximumQueued = 1024;
    readonly Channel<ControlRoomChannelOutput> _output = Channel.CreateBounded<ControlRoomChannelOutput>(new BoundedChannelOptions(MaximumQueued) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    readonly TaskCompletionSource<string> _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int _ended;

    /// <inheritdoc/>
    public string Id { get; } = id;

    /// <inheritdoc/>
    public string ClosedWith { get; private set; } = string.Empty;

    /// <summary>Gets the wait for the environment to say that the channel is open, which completes with the error code of a refusal, or empty.</summary>
    public Task<string> Opened => _opened.Task;

    /// <inheritdoc/>
    public IAsyncEnumerable<ControlRoomChannelOutput> Output(CancellationToken cancellationToken) => _output.Reader.ReadAllAsync(cancellationToken);

    /// <inheritdoc/>
    public ValueTask Write(ReadOnlyMemory<byte> data) =>
        outbound.WriteAsync(new() { Kind = TunnelFrameKind.Data, RequestId = Id, Channel = Id, Stream = "stdin", Payload = data.ToArray() });

    /// <inheritdoc/>
    public ValueTask Resize(int rows, int columns) =>
        outbound.WriteAsync(new() { Kind = TunnelFrameKind.Resize, RequestId = Id, Channel = Id, Payload = ControlRoomJson.Write(new { rows, columns }) });

    /// <summary>Takes a frame the environment sent for this channel.</summary>
    /// <param name="frame">The frame.</param>
    public void Receive(TunnelFrame frame)
    {
        switch (frame.Kind)
        {
            case TunnelFrameKind.Opened:
                _opened.TrySetResult(string.Empty);
                break;

            case TunnelFrameKind.Data:
                if (!_output.Writer.TryWrite(new(frame.Stream, frame.Payload)))
                {
                    // A holder that does not read cannot make the control plane hold what it does not take.
                    End(ControlRoomErrors.TooManyRequests, true);
                }

                break;

            case TunnelFrameKind.Error:
                End(frame.ErrorCode, false);
                break;

            case TunnelFrameKind.Response:
                End(string.Empty, false);
                break;
        }
    }

    /// <summary>Ends the channel because the tunnel closed.</summary>
    public void Lost() => End(ControlRoomErrors.ChannelClosed, false);

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        End(string.Empty, true);
        return ValueTask.CompletedTask;
    }

    void End(string code, bool tellEnvironment)
    {
        if (Interlocked.Exchange(ref _ended, 1) == 1)
        {
            return;
        }

        ClosedWith = code;
        _opened.TrySetResult(code.Length > 0 ? code : ControlRoomErrors.ChannelClosed);
        if (tellEnvironment)
        {
            outbound.TryWrite(new() { Kind = TunnelFrameKind.Cancel, RequestId = Id, Channel = Id });
        }

        _output.Writer.TryComplete();
    }
}
