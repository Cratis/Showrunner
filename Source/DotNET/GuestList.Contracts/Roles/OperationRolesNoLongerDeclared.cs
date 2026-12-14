// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.Roles;

/// <summary>
/// A product reports that a command or a query it reported is gone.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment the product reports from.</param>
/// <param name="Kind">Whether the operation was a <c>Command</c> or a <c>Query</c>.</param>
/// <param name="Name">The name of the operation.</param>
[EventType]
[Public]
[Audience]
public record OperationRolesNoLongerDeclared(Product Product, EnvironmentName Environment, string Kind, string Name);
