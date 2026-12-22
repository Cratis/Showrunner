// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_KubernetesControlRoomRegistration;

public sealed class RecordingHandler : HttpMessageHandler
{
    public string Path { get; private set; } = string.Empty;

    public string Body { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public string Authorization { get; private set; } = string.Empty;

    public HttpStatusCode Answer { get; set; } = HttpStatusCode.OK;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Path = request.RequestUri!.AbsolutePath;
        Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        ContentType = request.Content?.Headers.ContentType?.MediaType ?? string.Empty;
        Authorization = request.Headers.Authorization?.ToString() ?? string.Empty;
        return new HttpResponseMessage(Answer);
    }
}
#endif
