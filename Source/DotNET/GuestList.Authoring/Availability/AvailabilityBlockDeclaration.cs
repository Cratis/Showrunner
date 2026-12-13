// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// An availability block a product's model declares.
/// </summary>
/// <param name="Name">The name of the block.</param>
/// <param name="Description">What the block is for; empty when the model does not say.</param>
/// <param name="Source">Where in the model it is declared; empty when unknown.</param>
/// <param name="Alternatives">The ways the block opens. Any one of them opens it.</param>
public record AvailabilityBlockDeclaration(string Name, string Description, string Source, IEnumerable<AvailabilityAlternative> Alternatives);
