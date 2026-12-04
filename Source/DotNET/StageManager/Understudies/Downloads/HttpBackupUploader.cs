// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Http.Headers;
using Cratis.DependencyInjection;

namespace Cratis.Showrunner.StageManager.Understudies.Downloads;

/// <summary>
/// <see cref="IBackupUploader"/> over HTTPS. The address is the capability, so nothing else is sent to identify the Understudy. It follows no redirect: an address that
/// answers with one is refused, so a request cannot send a backup anywhere but where it said.
/// </summary>
[Singleton]
public class HttpBackupUploader : IBackupUploader
{
    /// <summary>
    /// The name of the header that carries the checksum of the content.
    /// </summary>
    public const string ChecksumHeader = "X-Content-SHA256";

    static readonly HttpClient _client = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    /// <inheritdoc/>
    public async Task UploadAsync(Uri address, Stream content, long length, string sha256, CancellationToken cancellationToken)
    {
        if (address.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Backups are only sent over HTTPS.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Put, address) { Content = new StreamContent(content) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentLength = length;
        request.Headers.Add(ChecksumHeader, sha256);
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
