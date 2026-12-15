// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Operators;

/// <summary>
/// Where the facts of the watchdog are published: the outbox of an event store of the Chronicle a Production runs. The link of that Chronicle to the
/// operator, which the environment's one enrollment sets up, carries them.
/// </summary>
public sealed class StageManagerWatchdogReportingArgs
{
    /// <summary>
    /// Gets the namespace of the Production whose Chronicle is used.
    /// </summary>
    public required string ProductionNamespace { get; init; }

    /// <summary>
    /// Gets the name of the Production.
    /// </summary>
    public required string ProductionName { get; init; }

    /// <summary>
    /// Gets the event store whose outbox the facts are appended to.
    /// </summary>
    public required string EventStore { get; init; }

    /// <summary>
    /// Gets the namespace of the event store. Defaults to <c>Default</c>.
    /// </summary>
    public string Namespace { get; init; } = "Default";

    /// <summary>
    /// Gets the audience the facts are addressed to, or empty for no one in particular.
    /// </summary>
    public string OperatorAudience { get; init; } = string.Empty;
}
