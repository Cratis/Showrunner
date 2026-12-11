// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Showrunner.GuestList.Authoring.Decisions;

/// <summary>
/// Recorded when an operator decided to withdraw an audience that was held. It is the operator side's own
/// fact, in the stream of the product; the outbox publishes it as <c>AudienceWithdrawn</c>.
/// </summary>
/// <param name="Level">Whom the audience is withdrawn from.</param>
/// <param name="TenantId">The tenant, for <see cref="AudienceLevel.Tenant"/> and <see cref="AudienceLevel.User"/>.</param>
/// <param name="UserId">The user, for <see cref="AudienceLevel.User"/>.</param>
/// <param name="Audience">The audience withdrawn.</param>
/// <param name="ClientId">The client id of the system, for <see cref="AudienceLevel.NamedSystem"/>.</param>
/// <param name="Kind">The kind of the system, for <see cref="AudienceLevel.NamedSystem"/>.</param>
/// <param name="Rehearsal">The rehearsal, for <see cref="AudienceLevel.Rehearsal"/>; <see langword="null"/> for a decision recorded before rehearsals.</param>
[EventType]
[SuppressMessage("Design", "CHR0012:Event types should avoid nullable properties", Justification = "The rehearsal was added in place to a fact that has shipped. Chronicle evolves a generation in place only by optional or nullable additions, and a fact recorded before has no rehearsal.")]
public record AudienceWithdrawalDecided(AudienceLevel Level, TenantId TenantId, UserId UserId, AudienceName Audience, SystemClientId ClientId, SystemKind Kind, RehearsalName? Rehearsal = null);
