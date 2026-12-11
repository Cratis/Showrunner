// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Showrunner.GuestList.Contracts.Audiences;

/// <summary>
/// Published when an operator grants an audience to a tenant, a user, the system, one named system or one rehearsal. The
/// decision is dated by when it occurred: the newest decision about the same audience at the same level wins, and a grant
/// that arrives twice is recorded once. <see cref="TenantId"/>, <see cref="UserId"/>, <see cref="ClientId"/> and
/// <see cref="Rehearsal"/> are empty when the level does not name them. An <see cref="AudienceLevel.System"/> grant names no
/// system and means the product-wide system holder.
/// </summary>
/// <param name="Product">The product the decision is for.</param>
/// <param name="Level">Whom the audience is granted to.</param>
/// <param name="TenantId">The tenant, for <see cref="AudienceLevel.Tenant"/> and <see cref="AudienceLevel.User"/>.</param>
/// <param name="UserId">The user, for <see cref="AudienceLevel.User"/>.</param>
/// <param name="Audience">The audience granted.</param>
/// <param name="ClientId">The client id of the system, for <see cref="AudienceLevel.NamedSystem"/>.</param>
/// <param name="Kind">The kind of the system, for <see cref="AudienceLevel.NamedSystem"/>; <see cref="SystemKind.None"/> otherwise.</param>
/// <param name="Rehearsal">The rehearsal, for <see cref="AudienceLevel.Rehearsal"/>; <see langword="null"/> for a decision published before rehearsals.</param>
[EventType]
[SuppressMessage("Design", "CHR0012:Event types should avoid nullable properties", Justification = "The rehearsal was added in place to an event that has shipped. Chronicle evolves a generation in place only by optional or nullable additions, and an event published before has no rehearsal.")]
[Public]
[Audience]
public record AudienceGranted(Product Product, AudienceLevel Level, TenantId TenantId, UserId UserId, AudienceName Audience, SystemClientId ClientId, SystemKind Kind, RehearsalName? Rehearsal = null);
