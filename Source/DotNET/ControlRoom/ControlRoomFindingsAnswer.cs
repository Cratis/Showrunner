// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The findings that are open in an environment, which is what the control plane compares what it has been told with. The watchdog publishes a finding once when it opens and once
/// when it closes, so a fact that the control plane missed would otherwise leave it wrong for good.
/// </summary>
/// <param name="At">When it was read.</param>
/// <param name="Findings">The open findings, the most severe and oldest first, at most <see cref="Maximum"/>.</param>
/// <param name="Truncated">Whether there were more.</param>
public record ControlRoomFindingsAnswer(DateTimeOffset At, IReadOnlyList<ControlRoomFinding> Findings, bool Truncated)
{
    /// <summary>The most findings an answer holds.</summary>
    public const int Maximum = 200;
}
