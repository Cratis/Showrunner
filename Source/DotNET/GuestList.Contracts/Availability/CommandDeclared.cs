// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when the application has a command it did not have when it last reported, so an operator can
/// pick it to suspend. The name is what the path ends with, so a command never changes: one that moves is no longer declared
/// at the old path and declared at the new one.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="Path">The path of the command, as <see cref="PartSuspended"/> addresses it.</param>
/// <param name="Name">The name to show.</param>
[EventType]
[Public]
[Audience]
public record CommandDeclared(Product Product, EnvironmentName Environment, PartPath Path, string Name);
