// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Thrown from the middle of an operation that the environment refuses for a reason it can name, so that the refusal is answered with that code and not as a failure.
/// </summary>
/// <param name="code">The error code, one of <see cref="Cratis.Showrunner.ControlRoom.ControlRoomErrors"/>.</param>
public class ControlRoomRefusedException(string code) : Exception("The control room refused the request: " + code)
{
    /// <summary>
    /// Gets the error code.
    /// </summary>
    public string Code { get; } = code;
}
