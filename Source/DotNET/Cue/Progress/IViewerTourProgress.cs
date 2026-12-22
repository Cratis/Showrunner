// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// Defines how to read a person's guided-tour progress.
/// </summary>
public interface IViewerTourProgress
{
    /// <summary>
    /// Gets a person's guided-tour progress.
    /// </summary>
    /// <param name="viewer">The person.</param>
    /// <returns>The person's progress; no tours if they have no history.</returns>
    Task<ViewerProgress> Of(ViewerSubject viewer);
}
