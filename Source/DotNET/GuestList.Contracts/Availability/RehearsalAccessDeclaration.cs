// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Who a rehearsal the product's application declares is there for: the audiences a caller must hold to select it, and to
/// override availability inside it. Audiences are held as in production; a rehearsal's own preset and an operator's grants
/// for the rehearsal never make it selectable.
/// </summary>
/// <remarks>
/// The application's authorization policy for the rehearsal is not reported: it is the application's concern, and a caller
/// the availability lets through may still be refused by it.
/// </remarks>
/// <param name="Rehearsal">The rehearsal, as it is named in <see cref="RehearsalDeclaration.Name"/>.</param>
/// <param name="Availability">
/// The ways the rehearsal is available for selection: a caller who holds every audience of one alternative may select it.
/// Empty when the rehearsal declares no availability, and its authorization alone decides.
/// </param>
/// <param name="OverridesAvailability">
/// The ways availability overrides are available inside the rehearsal: a caller in it who holds every audience of one
/// alternative may override availability as far as the rehearsal allows. Empty when the rehearsal declares none.
/// </param>
public record RehearsalAccessDeclaration(RehearsalName Rehearsal, IEnumerable<AvailabilityAlternative> Availability, IEnumerable<AvailabilityAlternative> OverridesAvailability);
