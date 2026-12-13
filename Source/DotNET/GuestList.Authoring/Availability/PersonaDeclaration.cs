// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// A persona a product's model declares.
/// </summary>
/// <param name="Name">The name of the persona.</param>
/// <param name="Audiences">The audiences the model gives the persona.</param>
public record PersonaDeclaration(string Name, IEnumerable<AudienceName> Audiences);
