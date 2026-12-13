// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// An audience a product's model declares.
/// </summary>
/// <param name="Name">The name of the audience.</param>
/// <param name="Description">What the audience is; empty when the model does not say.</param>
/// <param name="Source">Where in the model it is declared; empty when unknown.</param>
public record AudienceDeclaration(AudienceName Name, string Description, string Source);
