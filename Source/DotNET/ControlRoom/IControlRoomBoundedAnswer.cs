// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// An answer that says how much of it was cut and masked, so that the audit can record it.
/// </summary>
public interface IControlRoomBoundedAnswer
{
    /// <summary>Gets how many values were masked.</summary>
    int Redacted { get; }

    /// <summary>Gets a value indicating whether the answer was cut to its limit.</summary>
    bool Truncated { get; }
}
