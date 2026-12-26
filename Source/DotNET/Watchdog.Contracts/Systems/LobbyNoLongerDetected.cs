// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Systems;

/// <summary>
/// The operator found that the environment no longer runs an onboarding lobby.
/// </summary>
[EventType]
[Public]
[Audience]
public record LobbyNoLongerDetected;
