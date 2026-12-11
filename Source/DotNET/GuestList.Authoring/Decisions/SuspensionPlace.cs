// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Decisions;

/// <summary>
/// Where a part is suspended: the level and whom at that level the decision names.
/// </summary>
/// <param name="Level">The level.</param>
/// <param name="TenantId">The tenant, for <see cref="SuspensionLevel.Tenant"/> and <see cref="SuspensionLevel.User"/>; empty otherwise.</param>
/// <param name="UserId">The user, for <see cref="SuspensionLevel.User"/>; empty otherwise.</param>
/// <param name="Rehearsal">The rehearsal, for <see cref="SuspensionLevel.Rehearsal"/>; empty or <see langword="null"/> otherwise.</param>
public record SuspensionPlace(SuspensionLevel Level, TenantId TenantId, UserId UserId, RehearsalName? Rehearsal = null)
{
    /// <summary>
    /// Gets the place a command decides about.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <returns>The place.</returns>
    public static SuspensionPlace Of(ISuspensionDecision decision) => new(decision.Level, decision.TenantId, decision.UserId, decision.Rehearsal);

    /// <summary>
    /// Gets the place a suspension was decided at.
    /// </summary>
    /// <param name="decided">The decision.</param>
    /// <returns>The place.</returns>
    public static SuspensionPlace Of(PartSuspensionDecided decided) => new(decided.Level, decided.TenantId, decided.UserId, decided.Rehearsal);

    /// <summary>
    /// Gets the place a resume was decided at.
    /// </summary>
    /// <param name="decided">The decision.</param>
    /// <returns>The place.</returns>
    public static SuspensionPlace Of(PartResumeDecided decided) => new(decided.Level, decided.TenantId, decided.UserId, decided.Rehearsal);
}
