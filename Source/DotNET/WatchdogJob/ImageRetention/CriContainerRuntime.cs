// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// The container runtime of a node, reached through its socket with the image service of the container runtime interface (<c>runtime.v1.ImageService</c>),
/// which containerd and CRI-O both serve. A call is an HTTP/2 request on the socket whose body is one framed message.
/// </summary>
public sealed class CriContainerRuntime : IContainerRuntime, IDisposable
{
    const string ListImagesPath = "/runtime.v1.ImageService/ListImages";
    const string RemoveImagePath = "/runtime.v1.ImageService/RemoveImage";

    readonly HttpClient _http;

    /// <summary>
    /// Initializes a new instance of the <see cref="CriContainerRuntime"/> class.
    /// </summary>
    /// <param name="socketPath">The path of the runtime's socket.</param>
    public CriContainerRuntime(string socketPath)
    {
#pragma warning disable CA2000 // The HttpClient owns the handler and disposes it.
        var handler = new SocketsHttpHandler
        {
            ConnectCallback = async (_, cancellationToken) =>
            {
                var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                try
                {
                    await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
        };
        _http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost"), Timeout = TimeSpan.FromSeconds(60) };
#pragma warning restore CA2000
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<NodeImage>> ListImages(CancellationToken cancellationToken) =>
        Protobuf.ListImagesResponse(await Call(ListImagesPath, [], cancellationToken));

    /// <inheritdoc/>
    public async Task RemoveImage(string image, CancellationToken cancellationToken) =>
        _ = await Call(RemoveImagePath, Protobuf.RemoveImageRequest(image), cancellationToken);

    /// <inheritdoc/>
    public void Dispose() => _http.Dispose();

    async Task<ReadOnlyMemory<byte>> Call(string path, byte[] message, CancellationToken cancellationToken)
    {
        static string? Header(HttpHeaders headers, string name) => headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

        using var content = new ByteArrayContent(Protobuf.Frame(message));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = content
        };
        request.Headers.TryAddWithoutValidation("te", "trailers");

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException error)
        {
            throw new ContainerRuntimeException($"the container runtime could not be reached ({error.GetType().Name})");
        }

        using (response)
        {
            var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // gRPC says how a call ended in a trailer, or in the headers when the call failed before it began.
            var status = Header(response.TrailingHeaders, "grpc-status") ?? Header(response.Headers, "grpc-status");
            if (!response.IsSuccessStatusCode || (status is not null && status != "0"))
            {
                throw new ContainerRuntimeException($"{path} failed: HTTP {(int)response.StatusCode}, gRPC status {status ?? "none"}, {Header(response.TrailingHeaders, "grpc-message") ?? Header(response.Headers, "grpc-message") ?? "no message"}");
            }

            try
            {
                return Protobuf.Unframe(body);
            }
            catch (InvalidDataException error)
            {
                throw new ContainerRuntimeException($"{path} answered with something that is not a response: {error.Message}");
            }
        }
    }
}
