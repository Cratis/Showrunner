// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Understudies;

/// <summary>
/// Where the Understudy reports its backups, rehearsals and restores: the outbox of the Chronicle's event store that the link to the operator carries.
/// </summary>
public sealed class UnderstudyReportingArgs
{
    /// <summary>
    /// Gets the event store whose outbox the facts are appended to. It is the one the link to the operator carries.
    /// </summary>
    public required string EventStore { get; init; }

    /// <summary>
    /// Gets the namespace of the event store. Defaults to Default.
    /// </summary>
    public string Namespace { get; init; } = "Default";

    /// <summary>
    /// Gets the audience the facts are addressed to, or empty when the outbox is not shared by more than one reader.
    /// </summary>
    public string OperatorAudience { get; init; } = string.Empty;

    /// <summary>
    /// Builds the spec of the reporting.
    /// </summary>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec() =>
        SpecExtensions.NewSpec()
            .Put("eventStore", EventStore)
            .Put("namespace", Namespace)
            .Put("operatorAudience", string.IsNullOrEmpty(OperatorAudience) ? null : OperatorAudience);
}
