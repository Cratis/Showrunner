// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Decisions;

/// <summary>
/// A part an operator has suspended and not resumed.
/// </summary>
/// <param name="Level">Whom the part is suspended for.</param>
/// <param name="TenantId">The tenant, for <see cref="SuspensionLevel.Tenant"/> and <see cref="SuspensionLevel.User"/>; empty otherwise.</param>
/// <param name="UserId">The user, for <see cref="SuspensionLevel.User"/>; empty otherwise.</param>
/// <param name="Part">The path of the part.</param>
/// <param name="Since">When the operator suspended it.</param>
/// <param name="Rehearsal">The rehearsal, for <see cref="SuspensionLevel.Rehearsal"/>; empty or <see langword="null"/> otherwise.</param>
public record HeldSuspension(SuspensionLevel Level, TenantId TenantId, UserId UserId, PartPath Part, DateTimeOffset Since, RehearsalName? Rehearsal = null)
{
    /// <summary>
    /// Gets whether another suspension is held at the same place outside any rehearsal: the same level, tenant, user and part.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="user">The user.</param>
    /// <param name="part">The part.</param>
    /// <returns><see langword="true"/> when it is the same place; otherwise <see langword="false"/>.</returns>
    public bool IsAt(SuspensionLevel level, TenantId tenant, UserId user, PartPath part) => IsAt(new SuspensionPlace(level, tenant, user), part);

    /// <summary>
    /// Gets whether another suspension is held at the same place: the same level, tenant, user, rehearsal and part. A
    /// rehearsal is the same whatever its case.
    /// </summary>
    /// <param name="place">The place: the level, tenant, user and rehearsal.</param>
    /// <param name="part">The part.</param>
    /// <returns><see langword="true"/> when it is the same place; otherwise <see langword="false"/>.</returns>
    public bool IsAt(SuspensionPlace place, PartPath part) =>
        Level == place.Level &&
        Part == part &&
        (TenantId?.Value ?? string.Empty) == (place.TenantId?.Value ?? string.Empty) &&
        (UserId?.Value ?? string.Empty) == (place.UserId?.Value ?? string.Empty) &&
        RehearsalName.AreSame(Rehearsal, place.Rehearsal);
}
