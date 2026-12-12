// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Decisions;

/// <summary>
/// How the operator side holds the rehearsal of a decision: only a decision at the rehearsal level names one, and every other
/// decision holds none, as the decisions kept from before rehearsals do.
/// </summary>
public static class HeldRehearsal
{
    /// <summary>
    /// Gets the rehearsal a decision is held with.
    /// </summary>
    /// <param name="rehearsal">The rehearsal the decision names, if any.</param>
    /// <returns>The rehearsal, or <see langword="null"/> when the decision names none.</returns>
    public static RehearsalName? Of(RehearsalName? rehearsal) => string.IsNullOrEmpty(rehearsal?.Value) ? null : rehearsal;
}
