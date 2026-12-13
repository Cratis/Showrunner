// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when the application declares a rehearsal it did not declare when it last reported, with its
/// preset and who it is there for. Rehearsal names are compared without regard to case.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Name">The name of the rehearsal.</param>
/// <param name="Description">What the rehearsal is for; empty when the application does not say.</param>
/// <param name="Grants">The audiences the rehearsal's preset grants, in ordinal order.</param>
/// <param name="Suspends">The parts the rehearsal's preset suspends, in ordinal order.</param>
/// <param name="Availability">Who may select the rehearsal; empty when the application does not say.</param>
/// <param name="OverridesAvailability">Who may override availability inside the rehearsal; empty when the application does not say.</param>
[EventType]
[Public]
[Audience]
public record RehearsalDeclared(
    Product Product,
    EnvironmentName Environment,
    RehearsalName Name,
    string Description,
    IEnumerable<AudienceName> Grants,
    IEnumerable<PartPath> Suspends,
    IEnumerable<AvailabilityAlternative> Availability,
    IEnumerable<AvailabilityAlternative> OverridesAvailability);
