// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// One message on the tunnel, in either direction. Requests and their answers share a <see cref="RequestId"/>, so many are in flight on the one connection.
/// </summary>
[ProtoContract]
public class TunnelFrame
{
    /// <summary>Gets or sets what the frame is.</summary>
    [ProtoMember(1)]
    public TunnelFrameKind Kind { get; set; }

    /// <summary>Gets or sets the id that ties an answer or a cancellation to its request. Empty for hello and heartbeat.</summary>
    [ProtoMember(2)]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Gets or sets the operation of a request, one of <see cref="ControlRoomOperations"/>.</summary>
    [ProtoMember(3)]
    public string Operation { get; set; } = string.Empty;

    /// <summary>Gets or sets the JSON of the request, the answer or the hello.</summary>
    [ProtoMember(4)]
#pragma warning disable CA1819 // The payload is raw bytes on the wire.
    public byte[] Payload { get; set; } = [];
#pragma warning restore CA1819

    /// <summary>Gets or sets the signed <see cref="ControlRoomGrant"/> that lets the environment run the request.</summary>
    [ProtoMember(5)]
    public string Grant { get; set; } = string.Empty;

    /// <summary>Gets or sets the stable code of an error, one of <see cref="ControlRoomErrors"/>.</summary>
    [ProtoMember(6)]
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether this is the last frame of the answer to its request.</summary>
    [ProtoMember(7)]
    public bool Final { get; set; }

    /// <summary>Gets or sets the id of the channel a <see cref="TunnelFrameKind.Open"/>, <see cref="TunnelFrameKind.Data"/> or <see cref="TunnelFrameKind.Resize"/> frame belongs to.</summary>
    [ProtoMember(8)]
    public string Channel { get; set; } = string.Empty;

    /// <summary>Gets or sets which stream a <see cref="TunnelFrameKind.Data"/> frame is on: <c>stdin</c>, <c>stdout</c> or <c>stderr</c>.</summary>
    [ProtoMember(9)]
    public string Stream { get; set; } = string.Empty;
}
