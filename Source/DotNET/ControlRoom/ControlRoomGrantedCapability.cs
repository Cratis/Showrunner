// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// One capability a grant gives, on what, and within which limits.
/// </summary>
/// <param name="Name">A capability of <see cref="ControlRoomCapabilities"/>, or a glob such as <c>chronicle.*</c>.</param>
/// <param name="Target">What it may act on, as <c>namespace/name</c> with an optional trailing <c>*</c>, or a Chronicle or MongoDB target the capability defines. Empty means everything the environment's own policy reaches.</param>
/// <param name="Limits">The limits, or null for none beyond the environment's policy.</param>
public record ControlRoomGrantedCapability(string Name, string Target = "", ControlRoomGrantLimits? Limits = null);
