// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Asks what the pods use.
/// </summary>
/// <param name="Namespace">One namespace, or empty for every namespace the control room may act in.</param>
public record MetricsRequest(string Namespace)
{
    /// <summary>The most pods an answer holds, the heaviest by CPU first, so the answer is bounded however large the cluster is.</summary>
    public const int MaximumPods = 200;
}
