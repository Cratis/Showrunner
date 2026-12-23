// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// The images of a node, as the container runtime holds them.
/// </summary>
public interface IContainerRuntime
{
    /// <summary>
    /// Lists the images on the node.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The images.</returns>
    Task<IReadOnlyList<NodeImage>> ListImages(CancellationToken cancellationToken);

    /// <summary>
    /// Removes an image.
    /// </summary>
    /// <param name="image">The image id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the image is gone.</returns>
    Task RemoveImage(string image, CancellationToken cancellationToken);
}
