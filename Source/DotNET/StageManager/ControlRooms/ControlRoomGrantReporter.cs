// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Threading.Channels;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Tells the control plane when a grant changes state, over the tunnel of the control room the grant belongs to, so that the plane mirrors what the
/// environment holds. A tunnel that is not open now gets the full set when it opens again, so nothing is lost by a report that has nowhere to go.
/// </summary>
public class ControlRoomGrantReporter
{
    readonly ConcurrentDictionary<string, ChannelWriter<TunnelFrame>> _tunnels = new(StringComparer.Ordinal);

    /// <summary>
    /// Attaches the outgoing side of an open tunnel.
    /// </summary>
    /// <param name="controlRoom">The key of the control room, as namespace and name.</param>
    /// <param name="writer">The writer of the frames that leave on the tunnel.</param>
    public void Attach(string controlRoom, ChannelWriter<TunnelFrame> writer) => _tunnels[controlRoom] = writer;

    /// <summary>
    /// Detaches a tunnel that closed.
    /// </summary>
    /// <param name="controlRoom">The key of the control room.</param>
    /// <param name="writer">The writer that was attached, so that a tunnel opened in its place is kept.</param>
    public void Detach(string controlRoom, ChannelWriter<TunnelFrame> writer) =>
        ((ICollection<KeyValuePair<string, ChannelWriter<TunnelFrame>>>)_tunnels).Remove(new(controlRoom, writer));

    /// <summary>
    /// Reports a change in the state of a grant.
    /// </summary>
    /// <param name="controlRoom">The key of the control room.</param>
    /// <param name="state">The state.</param>
    /// <returns><see langword="true"/> when it was handed to an open tunnel.</returns>
    public bool Report(string controlRoom, ControlRoomGrantState state) =>
        _tunnels.TryGetValue(controlRoom, out var writer)
        && writer.TryWrite(new() { Kind = TunnelFrameKind.GrantState, Payload = ControlRoomJson.Write(state) });

    /// <summary>
    /// Sends every grant a control room holds, which is what a tunnel does when it opens.
    /// </summary>
    /// <param name="controlRoom">The key of the control room.</param>
    /// <param name="set">The grants.</param>
    /// <returns><see langword="true"/> when it was handed to an open tunnel.</returns>
    public bool ReportAll(string controlRoom, ControlRoomGrantSet set) =>
        _tunnels.TryGetValue(controlRoom, out var writer)
        && writer.TryWrite(new() { Kind = TunnelFrameKind.GrantState, Payload = ControlRoomJson.Write(set) });
}
