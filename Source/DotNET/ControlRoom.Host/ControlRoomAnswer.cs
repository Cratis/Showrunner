// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// How an environment answered a request.
/// </summary>
/// <param name="Succeeded">Whether the environment ran it.</param>
/// <param name="ErrorCode">When it did not, one of <see cref="ControlRoomErrors"/>, or <c>not-connected</c> or <c>timeout</c> when it never answered.</param>
/// <param name="Payload">The JSON of the answer, when it succeeded.</param>
public record ControlRoomAnswer(bool Succeeded, string ErrorCode, ReadOnlyMemory<byte> Payload)
{
    /// <summary>
    /// Gets the answer for an environment whose tunnel is not open.
    /// </summary>
    public static ControlRoomAnswer NotConnected { get; } = new(false, "not-connected", default);

    /// <summary>
    /// Gets the answer for an environment that did not answer in time.
    /// </summary>
    public static ControlRoomAnswer TimedOut { get; } = new(false, "timeout", default);
}
