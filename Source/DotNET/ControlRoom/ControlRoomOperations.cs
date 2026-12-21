// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The operations an environment may be asked to run. The tunnel carries these and nothing else: it is typed operations, not a proxy of
/// arbitrary calls. An environment answers only the ones its control room resource allows.
/// </summary>
public static class ControlRoomOperations
{
    /// <summary>Reports whether the environment is running: its version and the state of its workloads.</summary>
    public const string Status = "status";

    /// <summary>Restarts one deployment with a rolling restart.</summary>
    public const string RestartDeployment = "restart-deployment";
}
