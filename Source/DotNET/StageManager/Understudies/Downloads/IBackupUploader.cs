// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// Sends a file to the operator over a connection the Understudy opens itself.
/// </summary>
public interface IBackupUploader
{
    /// <summary>
    /// Sends the content to the address, which accepts it once.
    /// </summary>
    /// <param name="address">The address from the request.</param>
    /// <param name="content">The content.</param>
    /// <param name="length">The length of the content.</param>
    /// <param name="sha256">The SHA-256 of the content as lowercase hexadecimal, from the manifest, so the receiver can check what it got.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the receiver accepted the content.</returns>
    /// <exception cref="HttpRequestException">Thrown when the receiver refused it.</exception>
    Task UploadAsync(Uri address, Stream content, long length, string sha256, CancellationToken cancellationToken);
}
