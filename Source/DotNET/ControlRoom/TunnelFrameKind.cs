// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What a <see cref="TunnelFrame"/> is.
/// </summary>
public enum TunnelFrameKind
{
    /// <summary>The first frame an environment sends: who it is and what it can do.</summary>
    Hello = 0,

    /// <summary>A frame that says the connection is alive, sent by both sides.</summary>
    Heartbeat = 1,

    /// <summary>The control plane asks the environment to run an operation.</summary>
    Request = 2,

    /// <summary>The environment answers a request. A long answer is several frames; the last one is final.</summary>
    Response = 3,

    /// <summary>The environment could not answer a request, or refused it.</summary>
    Error = 4,

    /// <summary>The control plane no longer wants the answer to a request.</summary>
    Cancel = 5
}
