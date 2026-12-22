// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// Reads <see cref="ViewerProgress"/> from the current event store namespace.
/// </summary>
/// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
public class ViewerTourProgress(IReadModels readModels) : IViewerTourProgress
{
    /// <inheritdoc/>
    public async Task<ViewerProgress> Of(ViewerSubject viewer)
    {
        var id = ViewerId.For(viewer);
        var progress = await readModels.GetInstanceById<ViewerProgress>(id.Value);
        return progress?.Tours is null ? new ViewerProgress(id, []) : progress;
    }
}
