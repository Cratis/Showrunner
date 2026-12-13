// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when a rehearsal it declared before is there for someone else: who may select it, or who may
/// override availability inside it. Its preset is reported on its own, see <see cref="RehearsalPresetChanged"/>.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the rehearsal.</param>
/// <param name="Availability">Who may select the rehearsal; empty when the application does not say.</param>
/// <param name="OverridesAvailability">Who may override availability inside the rehearsal; empty when the application does not say.</param>
[EventType]
[Public]
[Audience]
public record RehearsalAccessChanged(Product Product, EnvironmentName Environment, RehearsalName Name, IEnumerable<AvailabilityAlternative> Availability, IEnumerable<AvailabilityAlternative> OverridesAvailability);
