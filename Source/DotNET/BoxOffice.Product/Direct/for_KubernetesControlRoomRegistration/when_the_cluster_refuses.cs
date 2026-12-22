// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_KubernetesControlRoomRegistration;

public class when_the_cluster_refuses : Specification
{
    string _directory;
    RecordingHandler _handler;
    HttpClient _http;
    KubernetesControlRoomRegistration _registration;
    Exception _exception;

    void Establish()
    {
        _directory = Path.Combine(Path.GetTempPath(), "sa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "namespace"), "keldakraft");
        File.WriteAllText(Path.Combine(_directory, "token"), "the-token");
        _handler = new() { Answer = HttpStatusCode.Forbidden };
        _http = new HttpClient(_handler) { BaseAddress = new Uri("https://cluster.example") };
        _registration = new(Options.Create(new BoxOfficeProductOptions()), _http, _directory);
    }

    async Task Because() => _exception = await Catch.Exception(() => _registration.Register("cfe1.code", "https://tunnel.example", CancellationToken.None));

    void Destroy()
    {
        _http.Dispose();
        _handler.Dispose();
        Directory.Delete(_directory, true);
    }

    [Fact] void should_say_it_failed() => _exception.ShouldBeOfExactType<HttpRequestException>();
    [Fact] void should_not_repeat_the_code() => _exception.Message.ShouldNotContain("cfe1.code");
}
#endif
