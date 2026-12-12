// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Availability.Audiences;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// The level the availability engine holds rehearsal grants and suspensions at, when it has one.
/// </summary>
/// <remarks>
/// An Arc with rehearsals has <c>AudienceLevel.Rehearsal</c>; an Arc without them does not. GuestList never feeds a rehearsal's
/// decisions at another level: a rehearsal's resume tagged as the system's would end a suspension of the system. So when the
/// engine has no rehearsal level, the decisions of rehearsals are not fed at all.
/// </remarks>
public static class RehearsalLevel
{
    /// <summary>
    /// Gets the engine's rehearsal level; <see langword="null"/> when the engine has none.
    /// </summary>
    public static AudienceLevel? Engine { get; } = Enum.TryParse<AudienceLevel>("Rehearsal", ignoreCase: false, out var level) ? level : null;
}
