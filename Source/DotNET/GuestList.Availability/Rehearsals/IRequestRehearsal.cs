// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Availability.Audiences;
using RehearsalName = Cratis.Showrunner.GuestList.Contracts.Audiences.RehearsalName;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// Defines how GuestList learns the rehearsal a request runs in, and the level the engine holds a rehearsal's decisions at,
/// so it can add what an operator granted and suspended for that rehearsal. It is the one place GuestList depends on how
/// the host resolves a rehearsal.
/// </summary>
/// <remarks>
/// The rehearsal is the one Arc resolved for the request from <c>x-cratis-rehearsal</c>, after its trust rules: a rehearsal a
/// caller may not select is refused by Arc and never reaches the availability engine. GuestList never reads the header
/// itself. The default, <see cref="ArcResolvedRehearsal"/>, reads it from the <see cref="AudienceSubject"/> the engine passes.
/// </remarks>
public interface IRequestRehearsal
{
    /// <summary>
    /// Gets the level the engine holds the grants and suspensions of a rehearsal at; <see langword="null"/> when it has none,
    /// in which case nothing of a rehearsal is fed to it.
    /// </summary>
    AudienceLevel? Level { get; }

    /// <summary>
    /// Gets the rehearsal a request runs in.
    /// </summary>
    /// <param name="subject">Who the request is for, as the engine describes it.</param>
    /// <returns>The rehearsal; <see cref="RehearsalName.NotSet"/> for production.</returns>
    RehearsalName Of(AudienceSubject subject);
}
