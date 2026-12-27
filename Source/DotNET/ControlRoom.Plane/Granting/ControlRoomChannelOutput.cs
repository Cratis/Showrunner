// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Plane.Environments;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// The output of a channel, as it arrives. Only the person who opened the channel sees it.
/// </summary>
/// <param name="Sequence">The position in the output.</param>
/// <param name="Stream">stdout, stderr or end.</param>
/// <param name="Text">The text.</param>
/// <param name="Ended">Whether the channel ended with this chunk.</param>
/// <param name="ClosedWith">How it ended.</param>
[ReadModel]
public record ControlRoomChannelOutput(int Sequence, string Stream, string Text, bool Ended, string ClosedWith)
{
    /// <summary>
    /// Observes the output of a channel.
    /// </summary>
    /// <param name="channelId">The channel.</param>
    /// <param name="hub">The <see cref="ControlRoomChannelHub"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>The output so far and as it arrives.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static ISubject<IEnumerable<ControlRoomChannelOutput>> OnChannel(string channelId, ControlRoomChannelHub hub, ControlRoomOperator operators)
    {
        var output = hub.Observe(channelId, operators.Subject).Select(chunks => (IEnumerable<ControlRoomChannelOutput>)[.. chunks.Select(_ => new ControlRoomChannelOutput(_.Sequence, _.Stream, _.Text, _.Ended, _.ClosedWith))]);
        return Subject.Create<IEnumerable<ControlRoomChannelOutput>>(Observer.Create<IEnumerable<ControlRoomChannelOutput>>(_ => { }), output);
    }
}
