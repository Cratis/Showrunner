// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when a rehearsal it declared before is described differently, or its preset grants or suspends
/// something else. Who the rehearsal is there for is reported on its own, see <see cref="RehearsalAccessChanged"/>.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the rehearsal.</param>
/// <param name="Description">What the rehearsal is for; empty when the application does not say.</param>
/// <param name="Grants">The audiences the rehearsal's preset grants, in ordinal order.</param>
/// <param name="Suspends">The parts the rehearsal's preset suspends, in ordinal order.</param>
[EventType]
[Public]
[Audience]
public record RehearsalPresetChanged(Product Product, EnvironmentName Environment, RehearsalName Name, string Description, IEnumerable<AudienceName> Grants, IEnumerable<PartPath> Suspends);
