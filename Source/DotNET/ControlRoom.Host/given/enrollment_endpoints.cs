// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.ControlRoom.Host.given;

/// <summary>
/// The enrollment endpoints on a real HTTP/2 server. TLS 1.3 with a client certificate is not available on every platform the specs run on, so the
/// connection is not encrypted and the certificate the client would have presented is put on the connection instead.
/// </summary>
public class enrollment_endpoints : an_enrollment_authority
{
    protected WebApplication _application;
    protected Uri _address;
    protected ControlRoomEnrollmentClient _client;
    protected ControlRoomEnrollmentCode _code;

    /// <summary>Completes when the last request has passed the endpoint, with whether the request still has the body it came with.</summary>
    protected TaskCompletionSource<bool> _bodyAfterLastRequest;
    X509Certificate2? _presented;

    protected async Task<HttpResponseMessage> Post(string route, HttpContent content)
    {
        using var http = new HttpClient();
        using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(_address, route))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = content
        };
        return await http.SendAsync(message);
    }

    async Task Establish()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http2));
        builder.Services.AddSingleton(_enrollment);
        builder.Services.AddSingleton(_authority);
        _application = builder.Build();
        _application.Use(async (context, next) =>
        {
            var after = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _bodyAfterLastRequest = after;
            var body = context.Request.Body;
            context.Connection.ClientCertificate = _presented;
            await next(context);
            after.SetResult(ReferenceEquals(body, context.Request.Body));
        });
        _application.MapControlRoomEnrollment();
        await _application.StartAsync();
        _address = new(_application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First());
        _client = new(TimeProvider.System, Transport);
        _code = new("https://direct.example.com", ControlRoomChain.Fingerprint(_root), "one", "secret");
    }

    async Task Destroy() => await _application.DisposeAsync();

    HttpMessageHandler Transport(RemoteCertificateValidationCallback validate, X509Certificate2? certificate)
    {
        _presented = certificate;
        return new to_the_endpoints(_address);
    }

    sealed class to_the_endpoints(Uri address) : DelegatingHandler(new SocketsHttpHandler { UseProxy = false })
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri = new(address, request.RequestUri!.AbsolutePath);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
#endif
