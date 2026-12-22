// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_KubernetesControlRoomRegistration;

public class when_registering : Specification
{
    string _directory;
    RecordingHandler _handler;
    HttpClient _http;
    KubernetesControlRoomRegistration _registration;

    void Establish()
    {
        _directory = Path.Combine(Path.GetTempPath(), "sa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "namespace"), "keldakraft\n");
        File.WriteAllText(Path.Combine(_directory, "token"), "the-token\n");
        _handler = new();
        _http = new HttpClient(_handler) { BaseAddress = new Uri("https://cluster.example") };
        _registration = new(Options.Create(new BoxOfficeProductOptions()), _http, _directory);
    }

    async Task Because() => await _registration.Register("cfe1.code", "https://tunnel.example", CancellationToken.None);

    void Destroy()
    {
        _http.Dispose();
        _handler.Dispose();
        Directory.Delete(_directory, true);
    }

    [Fact] void should_patch_the_named_secret_in_the_namespace_of_the_application() => _handler.Path.ShouldEqual("/api/v1/namespaces/keldakraft/secrets/direct-enrollment");
    [Fact] void should_merge_the_code_into_the_secret() => _handler.ContentType.ShouldEqual("application/merge-patch+json");
    [Fact] void should_carry_the_code() => _handler.Body.ShouldContain("cfe1.code");
    [Fact] void should_use_the_service_account_of_the_application() => _handler.Authorization.ShouldEqual("Bearer the-token");
}
#endif
