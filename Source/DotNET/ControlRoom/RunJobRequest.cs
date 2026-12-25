// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Starts one run of a CronJob that is marked as a remedy.
/// </summary>
/// <param name="Namespace">The namespace of the CronJob.</param>
/// <param name="CronJob">The name of the CronJob.</param>
public record RunJobRequest(string Namespace, string CronJob)
{
    /// <summary>The label a CronJob must carry, with the value <c>"true"</c>, for the tunnel to start it.</summary>
    public const string RemedyLabel = "showrunner.cratis.io/remedy";

    /// <summary>The label of a Job the tunnel started, with the name of the CronJob as its value.</summary>
    public const string RemedyOfLabel = "showrunner.cratis.io/remedy-of";
}
