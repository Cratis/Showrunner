// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Showrunner.BoxOffice.Contracts.Tenants;

/// <summary>
/// Published by Direct when an organization is registered as a tenant of the product. The product creates the
/// tenant and answers with <see cref="TenantProvisioned"/>. Replaces Direct's CustomerOrganizationRegistered
/// and the v1 OrganizationRegisteredForTenant.
/// </summary>
/// <param name="TenantId">The tenant this concerns.</param>
/// <param name="Name">The name of the organization.</param>
/// <param name="Creator">
/// Who registered the organization, or <see cref="Person.None"/> when the operator registered it before anyone signed in. The product then
/// creates the tenant with no initial member and still answers with <see cref="TenantProvisioned"/>.
/// </param>
/// <param name="CreatorRole">The role the creator holds in the tenant; empty when there is no creator.</param>
/// <param name="Origin">
/// Where the tenant came from, such as the invitation its organization was created from. It is different for every
/// registration, even when a tenant name is reused. It is <see langword="null"/> when the operator has none, such as a
/// self sign-up, and for every registration published before origins.
/// </param>
[EventType]
[SuppressMessage("Design", "CHR0012:Event types should avoid nullable properties", Justification = "Origin was added in place to a shipped event. An event published before origins or by an operator with no reference has no origin.")]
[Public]
[Audience]
public record TenantRegistered(TenantId TenantId, TenantName Name, Person Creator, TenantRole CreatorRole, OriginReference? Origin = null);
