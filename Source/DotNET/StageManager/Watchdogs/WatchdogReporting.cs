// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// Where the watchdog's facts are published: the outbox of an event store of the Chronicle a Production runs. The link of that Chronicle to the
/// operator, which the environment's one enrollment sets up, carries them.
/// </summary>
/// <param name="ProductionNamespace">The namespace of the Production whose Chronicle is used.</param>
/// <param name="ProductionName">The name of the Production.</param>
/// <param name="EventStore">The event store whose outbox the facts are appended to.</param>
/// <param name="Namespace">The namespace of the event store.</param>
/// <param name="OperatorAudience">The audience the facts are addressed to, or empty for no one in particular.</param>
public record WatchdogReporting(string ProductionNamespace, string ProductionName, string EventStore, string Namespace, string OperatorAudience);
