// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Systems;

/// <summary>
/// The operator found that the environment runs its own onboarding lobby (Cratis Ante), and where. Published when the lobby appears or one of these values changes, never as a heartbeat.
/// </summary>
/// <param name="Address">The public address of the lobby, what an invitation link is built on.</param>
/// <param name="Audience">The audience the lobby answers to, which what is addressed to it must name.</param>
/// <param name="RegistrationOpen">Whether the lobby takes self-service sign-ups.</param>
[EventType]
[Public]
[Audience]
public record LobbyDetected(string Address, string Audience, bool RegistrationOpen);
