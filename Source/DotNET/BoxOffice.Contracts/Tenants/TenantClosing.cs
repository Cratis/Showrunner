// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Showrunner.BoxOffice.Contracts.Tenants;

/// <summary>
/// Published by Direct when an organization is being deleted. The product tears the tenant down. Replaces the
/// v1 TenantDeleted.
/// </summary>
/// <param name="TenantId">The tenant this concerns.</param>
/// <param name="Origin">
/// The origin of the registration being closed: the same reference its <see cref="TenantRegistered"/> carried, on
/// every delivery. It is <see langword="null"/> when the operator tells none, including every closing published before origins.
/// </param>
[EventType]
[SuppressMessage("Design", "CHR0012:Event types should avoid nullable properties", Justification = "Origin was added in place to a shipped event. An event published before origins or by an operator with no reference has no origin.")]
[Public]
[Audience]
public record TenantClosing(TenantId TenantId, OriginReference? Origin = null);
