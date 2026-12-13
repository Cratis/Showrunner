// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// A gate a product's model declares: what opens one part of it.
/// </summary>
/// <param name="Target">The part of the model the gate guards, such as <c>Onboarding/Vessels/AddVessel</c>.</param>
/// <param name="Alternatives">The ways the gate opens. Any one of them opens it.</param>
public record GateDeclaration(string Target, IEnumerable<AvailabilityAlternative> Alternatives);
