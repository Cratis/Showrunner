// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// A context value a product's model provides for its conditions to read.
/// </summary>
/// <param name="Name">The name of the value.</param>
/// <param name="Type">The type of the value as the model wrote it; empty when unknown.</param>
/// <param name="Origin">Where the value comes from as the model wrote it; empty when unknown.</param>
/// <param name="Scope">Where the value is declared, as a dotted path; empty for the whole application.</param>
/// <param name="Required">Whether the value must exist.</param>
public record ContextValueDeclaration(string Name, string Type, string Origin, string Scope, bool Required);
