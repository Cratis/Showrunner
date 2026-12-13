// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when its model provides a context value, read by its conditions, that it did not provide when
/// it last reported. A value is the same value when it has the same name at the same scope.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Scope">Where the value is declared, as a dotted path; empty for the whole application.</param>
/// <param name="Name">The name of the value.</param>
/// <param name="Type">The type of the value as the model wrote it; empty when unknown.</param>
/// <param name="Origin">Where the value comes from as the model wrote it; empty when unknown.</param>
/// <param name="Required">Whether the value must exist.</param>
[EventType]
[Public]
[Audience]
public record ContextValueDeclared(Product Product, EnvironmentName Environment, string Scope, string Name, string Type, string Origin, bool Required);
