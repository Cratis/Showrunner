// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Suspensions;

/// <summary>
/// Published when an operator resumes a part that was suspended for a tenant, a user, the system or one rehearsal. It ends
/// the suspension of its own level only. The decision is dated by when it occurred: the newest decision about the same part
/// at the same level wins. <see cref="TenantId"/>, <see cref="UserId"/> and <see cref="Rehearsal"/> are empty when the level
/// does not name them.
/// </summary>
/// <param name="Product">The product the decision is for.</param>
/// <param name="Level">Whom the part is resumed for.</param>
/// <param name="TenantId">The tenant, for <see cref="SuspensionLevel.Tenant"/> and <see cref="SuspensionLevel.User"/>.</param>
/// <param name="UserId">The user, for <see cref="SuspensionLevel.User"/>.</param>
/// <param name="Part">The path of the part resumed.</param>
/// <param name="Rehearsal">The rehearsal, for <see cref="SuspensionLevel.Rehearsal"/>; <see langword="null"/> for a decision published before rehearsals.</param>
[EventType]
[SuppressMessage("Design", "CHR0012:Event types should avoid nullable properties", Justification = "The rehearsal was added in place to an event that has shipped. Chronicle evolves a generation in place only by optional or nullable additions, and an event published before has no rehearsal.")]
[Public]
[Audience]
public record PartResumed(Product Product, SuspensionLevel Level, TenantId TenantId, UserId UserId, PartPath Part, RehearsalName? Rehearsal = null);
