// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using Cratis.Arc.Availability.Audiences;
using RehearsalName = Cratis.Showrunner.GuestList.Contracts.Audiences.RehearsalName;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// Represents the default <see cref="IRequestRehearsal"/>: the rehearsal Arc resolved for the request, as the engine carries
/// it on <see cref="AudienceSubject"/>.
/// </summary>
/// <remarks>
/// An Arc with rehearsals puts the resolved rehearsal on <c>AudienceSubject.Rehearsal</c>. An Arc without them has no such
/// property, so every request is in production and nothing is added. The property is looked up once, by name, so this works
/// with either Arc without GuestList being built against the newer one. Once GuestList builds against an Arc with rehearsals,
/// this reads the property directly.
/// </remarks>
public class ArcResolvedRehearsal : IRequestRehearsal
{
    static readonly PropertyInfo? _rehearsal = typeof(AudienceSubject).GetProperty("Rehearsal", typeof(string));

    /// <inheritdoc/>
    public AudienceLevel? Level => RehearsalLevel.Engine;

    /// <inheritdoc/>
    public RehearsalName Of(AudienceSubject subject) =>
        _rehearsal?.GetValue(subject) is string name && RehearsalName.IsValidName(name) ? new(name) : RehearsalName.NotSet;
}
