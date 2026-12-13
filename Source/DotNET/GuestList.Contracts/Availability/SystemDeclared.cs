// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Audiences;

namespace Cratis.Showrunner.GuestList.Contracts.Availability;

/// <summary>
/// Published by the product when a system calls it that it did not know when it last reported, so an operator can pick the
/// system to grant an audience to, see <see cref="AudienceLevel.NamedSystem"/>. It says nothing about who holds which audience.
/// </summary>
/// <param name="Product">The product that reports.</param>
/// <param name="Environment">The environment the product reports from; not set when the product does not name it.</param>
/// <param name="ClientId">The client id of the system.</param>
/// <param name="Kind">The kind of the system.</param>
/// <param name="Name">The name to show; empty when the product does not know one.</param>
[EventType]
[Public]
[Audience]
public record SystemDeclared(Product Product, EnvironmentName Environment, SystemClientId ClientId, SystemKind Kind, string Name);
