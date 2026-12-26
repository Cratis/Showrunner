// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Systems;

/// <summary>
/// The operator found that the environment runs its own Cratis Identity, which receives the access decisions made for the product. Published when it appears, never as a heartbeat.
/// </summary>
[EventType]
[Public]
[Audience]
public record IdentityDetected;
