// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// What the control plane asks an environment to do.
/// </summary>
/// <param name="Subject">The person or agent it is done for. It is signed into the grant and recorded by the environment.</param>
/// <param name="Operation">One of <see cref="ControlRoomOperations"/>.</param>
/// <param name="Target">What it is done on, such as <c>namespace/name</c>, or empty.</param>
/// <param name="Payload">The JSON of the request, or empty.</param>
public record ControlRoomRequest(string Subject, string Operation, string Target, ReadOnlyMemory<byte> Payload)
{
    /// <summary>
    /// Gets how long the environment may take to answer before the control plane gives up.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
}
