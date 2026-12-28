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

    /// <summary>
    /// Gets the id of the stored grant the request runs under, or empty for a request that stands alone.
    /// </summary>
    public string GrantId { get; init; } = string.Empty;

    /// <summary>
    /// Gets the agent or harness that makes the request. <see cref="Subject"/> is the person it is made for.
    /// </summary>
    public string Actor { get; init; } = string.Empty;

    /// <summary>
    /// Gets the id of the session the request belongs to.
    /// </summary>
    public string Session { get; init; } = string.Empty;
}
