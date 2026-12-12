// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// A rehearsal the product's application declares, with its preset: what every request in the rehearsal gets on top of
/// production, before anything an operator decides at the rehearsal level.
/// </summary>
/// <param name="Name">The rehearsal.</param>
/// <param name="Description">What the rehearsal is for, as the application says; empty when it says nothing.</param>
/// <param name="Grants">The audiences the preset grants to every caller in the rehearsal, in the order of their names.</param>
/// <param name="Suspends">The parts the preset suspends in the rehearsal, in the order of their paths.</param>
public record RehearsalDeclaration(RehearsalName Name, string Description, IEnumerable<AudienceName> Grants, IEnumerable<PartPath> Suspends);
