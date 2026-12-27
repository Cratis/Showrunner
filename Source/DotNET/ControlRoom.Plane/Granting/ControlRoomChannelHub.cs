// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Holds the channels that are open, so that the commands that write to one and the query that reads it find it. A channel belongs to the person who opened it,
/// and ends when its grant is revoked, when the person closes it or when the tunnel goes away.
/// </summary>
/// <param name="sessions">The <see cref="IControlRoomSessions"/>.</param>
public class ControlRoomChannelHub(IControlRoomSessions sessions)
{
    const int MaximumKept = 500;
    readonly ConcurrentDictionary<string, OpenChannelEntry> _open = new(StringComparer.Ordinal);

    /// <summary>
    /// Opens a channel.
    /// </summary>
    /// <param name="request">What to open.</param>
    /// <param name="owner">The person who opens it.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The id of the channel, or the code of why it was not opened.</returns>
    public async Task<(string ChannelId, string ErrorCode)> Open(ControlRoomChannelRequest request, string owner, string environment, CancellationToken cancellationToken)
    {
        var opening = await sessions.OpenChannel(environment, request, cancellationToken);
        if (opening.Channel is null)
        {
            return (string.Empty, opening.ErrorCode);
        }

#pragma warning disable CA2000 // The subject lives as long as the channel and completes when it ends, in Pump.
        var open = new OpenChannelEntry(opening.Channel, owner, new ReplaySubject<ControlRoomChannelChunk>(MaximumKept));
#pragma warning restore CA2000
        _open[opening.Channel.Id] = open;
        _ = Task.Run(() => Pump(open), CancellationToken.None);
        return (opening.Channel.Id, string.Empty);
    }

    /// <summary>
    /// Finds a channel that a person owns.
    /// </summary>
    /// <param name="channelId">The channel.</param>
    /// <param name="owner">The person.</param>
    /// <returns>The channel, or null when there is none open that the person owns.</returns>
    public IControlRoomChannel? Find(string channelId, string owner) =>
        _open.TryGetValue(channelId, out var open) && open.Owner == owner ? open.Channel : null;

    /// <summary>
    /// Observes what a channel writes, from its start.
    /// </summary>
    /// <param name="channelId">The channel.</param>
    /// <param name="owner">The person.</param>
    /// <returns>The output so far and as it arrives, or nothing when the person owns no such channel.</returns>
    public IObservable<IEnumerable<ControlRoomChannelChunk>> Observe(string channelId, string owner) =>
        _open.TryGetValue(channelId, out var open) && open.Owner == owner
            ? open.Output.Scan(new List<ControlRoomChannelChunk>(), (all, next) => [.. all.Skip(Math.Max(0, all.Count - MaximumKept + 1)), next]).Select(_ => (IEnumerable<ControlRoomChannelChunk>)_)
            : Observable.Return<IEnumerable<ControlRoomChannelChunk>>([]);

    /// <summary>
    /// Closes a channel.
    /// </summary>
    /// <param name="channelId">The channel.</param>
    /// <param name="owner">The person.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Close(string channelId, string owner)
    {
        if (_open.TryGetValue(channelId, out var open) && open.Owner == owner)
        {
            await open.Channel.DisposeAsync();
        }
    }

    async Task Pump(OpenChannelEntry open)
    {
        var sequence = 0;
        try
        {
            await foreach (var output in open.Channel.Output(CancellationToken.None))
            {
                open.Output.OnNext(new(sequence++, output.Stream, System.Text.Encoding.UTF8.GetString(output.Data), false, string.Empty));
            }
        }
        finally
        {
            open.Output.OnNext(new(sequence, "end", string.Empty, true, open.Channel.ClosedWith));
            open.Output.OnCompleted();
            _open.TryRemove(open.Channel.Id, out _);
        }
    }

    sealed record OpenChannelEntry(IControlRoomChannel Channel, string Owner, ReplaySubject<ControlRoomChannelChunk> Output);
}
