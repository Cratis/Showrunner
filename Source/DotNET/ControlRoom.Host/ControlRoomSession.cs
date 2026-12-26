// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// One open tunnel: the frames waiting to be sent to the environment and the requests waiting for its answer.
/// </summary>
/// <param name="info">The <see cref="ControlRoomSessionInfo"/>.</param>
sealed class ControlRoomSession(ControlRoomSessionInfo info)
{
    /// <summary>The most bytes one answer may hold, over all its chunks.</summary>
    internal const int MaximumAnswerBytes = 4 * 1024 * 1024;

    /// <summary>The error an answer that is too large is completed with.</summary>
    internal const string AnswerTooLarge = "answer-too-large";

    const int MaximumOutbound = 256;

    readonly ConcurrentDictionary<string, Pending> _pending = new(StringComparer.Ordinal);

    /// <summary>Gets what is known about the environment.</summary>
    public ControlRoomSessionInfo Info { get; private set; } = info;

    /// <summary>Gets the frames waiting to go to the environment.</summary>
    /// <remarks>Bounded, and a frame is refused when it is full: an environment that stops reading cannot make the control plane hold what it does not take.</remarks>
    public Channel<TunnelFrame> Outbound { get; } = Channel.CreateBounded<TunnelFrame>(new BoundedChannelOptions(MaximumOutbound) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    /// <summary>Notes that a frame arrived.</summary>
    /// <param name="now">When.</param>
    public void Seen(DateTimeOffset now) => Info = Info with { LastSeen = now };

    /// <summary>
    /// Records the summary of the open findings a heartbeat carried.
    /// </summary>
    /// <param name="digest">The digest.</param>
    public void Summarized(ControlRoomDigest digest) => Info = Info with { Digest = digest };

    /// <summary>
    /// Records what the environment said before it closed the tunnel on purpose.
    /// </summary>
    /// <param name="goodbye">What it said.</param>
    /// <param name="now">The time.</param>
    public void SaidGoodbye(ControlRoomGoodbye goodbye, DateTimeOffset now) =>
        Info = Info with { Goodbye = goodbye, ExpectedBackBy = now.AddSeconds(Math.Clamp(goodbye.ExpectedAwaySeconds, 0, 3600)) };

    /// <summary>Starts waiting for the answer to a request.</summary>
    /// <param name="requestId">The id of the request.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The answer.</returns>
    public Task<ControlRoomAnswer> Expect(string requestId, CancellationToken cancellationToken)
    {
        var pending = new Pending();
        _pending[requestId] = pending;
        cancellationToken.Register(() => pending.Completion.TrySetCanceled(cancellationToken));
        return pending.Completion.Task;
    }

    /// <summary>Stops waiting for an answer.</summary>
    /// <param name="requestId">The id of the request.</param>
    public void Forget(string requestId) => _pending.TryRemove(requestId, out _);

    /// <summary>Takes an answer frame.</summary>
    /// <param name="frame">The frame.</param>
    public void Answer(TunnelFrame frame)
    {
        if (!_pending.TryGetValue(frame.RequestId, out var pending))
        {
            return;
        }

        if (frame.Kind == TunnelFrameKind.Error)
        {
            _pending.TryRemove(frame.RequestId, out _);
            pending.Completion.TrySetResult(new(false, frame.ErrorCode, default));
            return;
        }

        pending.Bytes += frame.Payload?.Length ?? 0;
        if (pending.Bytes > MaximumAnswerBytes)
        {
            // An answer is held in memory until it is whole, so an environment may not make it as large as it likes.
            _pending.TryRemove(frame.RequestId, out _);
            pending.Completion.TrySetResult(new(false, AnswerTooLarge, default));
            return;
        }

        pending.Chunks.Add(frame.Payload ?? []);
        if (!frame.Final)
        {
            return;
        }

        _pending.TryRemove(frame.RequestId, out _);
        pending.Completion.TrySetResult(new(true, string.Empty, pending.Chunks.SelectMany(_ => _).ToArray()));
    }

    /// <summary>Closes the session and ends every wait.</summary>
    public void Close()
    {
        Outbound.Writer.TryComplete();
        foreach (var pending in _pending.Values)
        {
            pending.Completion.TrySetResult(ControlRoomAnswer.NotConnected);
        }

        _pending.Clear();
    }

    sealed class Pending
    {
        /// <summary>Gets or sets how many bytes the chunks hold.</summary>
        public long Bytes { get; set; }

        /// <summary>Gets the chunks of the answer so far.</summary>
        public List<byte[]> Chunks { get; } = [];

        /// <summary>Gets the completion of the answer.</summary>
        public TaskCompletionSource<ControlRoomAnswer> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
